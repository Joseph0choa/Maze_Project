using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

// Hace que los menus funcionen en las gafas.
//
// Los Canvas de los menus estan en modo "Screen Space - Overlay", que en VR no se dibuja.
// Cuando hay unas gafas activas, este script los pasa a "World Space", los coloca frente
// al jugador (y los vuelve a centrar si gira la cabeza) y permite pulsar los botones
// apuntando con el control y apretando el gatillo o el boton A/X. Sin control, se apunta
// con la mirada.
//
// Se crea solo al iniciar el juego, no hay que agregarlo a ninguna escena. En el PC, sin
// gafas, no hace nada y los menus siguen funcionando con el raton.
public class VRMenuSupport : MonoBehaviour
{
    // Tamano del Canvas en pixeles (los botones de Dificultad llegan a x = +-478).
    const float CanvasWidthPixels = 1600f;
    const float CanvasHeightPixels = 900f;
    // Ancho del menu en metros cuando esta a MenuDistance (se escala si queda mas cerca).
    const float CanvasWidthMeters = 2.4f;
    const float MenuDistance = 2f;
    const float MinDistance = 0.4f;
    // Si el menu queda a mas de este angulo de la mirada, se vuelve a centrar.
    const float RecenterAngle = 40f;
    const float FollowSpeed = 5f;
    const float LaserLength = 3f;
    const float LaserWidth = 0.004f;
    const float ScanInterval = 0.5f;

    static VRMenuSupport instance;

    class MenuCanvas
    {
        public Canvas Canvas;
        public Vector3 TargetPosition;
        public Quaternion TargetRotation;
        public float TargetScale;
        public bool Placed;
    }

    readonly List<MenuCanvas> menus = new List<MenuCanvas>();
    readonly List<InputDevice> devices = new List<InputDevice>();
    readonly List<Selectable> selectables = new List<Selectable>();
    float nextScanTime;
    LineRenderer laser;
    GameObject hovered;
    GameObject pressed;
    bool buttonWasDown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateInstance()
    {
        if (instance != null) return;
        GameObject go = new GameObject("VRMenuSupport");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VRMenuSupport>();
        // Al cargar una escena se buscan sus menus en el siguiente Update.
        SceneManager.sceneLoaded += (scene, mode) => instance.nextScanTime = 0f;
    }

    void Update()
    {
        Camera cam = XRSettings.isDeviceActive ? VRHeadTracking.FindViewCamera() : null;
        if (cam == null)
        {
            ShowLaser(false, Vector3.zero, Vector3.zero);
            return;
        }

        if (Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime + ScanInterval;
            ConvertOverlayCanvases(cam);
        }

        menus.RemoveAll(m => m.Canvas == null); // Se destruyen al cambiar de escena
        foreach (MenuCanvas menu in menus)
        {
            if (menu.Canvas.isActiveAndEnabled) FollowHead(menu, cam);
        }

        UpdatePointer(cam);
    }

    // ---------------------------------------------------------------- Canvas

    void ConvertOverlayCanvases(Camera cam)
    {
        foreach (Canvas canvas in FindObjectsOfType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            RectTransform rect = (RectTransform)canvas.transform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(CanvasWidthPixels, CanvasHeightPixels);

            MenuCanvas menu = new MenuCanvas { Canvas = canvas };
            menus.Add(menu);
            FollowHead(menu, cam);
        }
    }

    void FollowHead(MenuCanvas menu, Camera cam)
    {
        Transform head = cam.transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
        forward.Normalize();

        // Recentra si el menu quedo fuera de la vista, muy arriba/abajo o lejos de su sitio
        // (por ejemplo, cuando el seguimiento de la cabeza empieza un frame despues).
        Vector3 toMenu = menu.TargetPosition - head.position;
        Vector3 toMenuFlat = Vector3.ProjectOnPlane(toMenu, Vector3.up);
        bool needsRecenter = !menu.Placed
            || toMenuFlat.sqrMagnitude < 0.01f
            || Vector3.Angle(toMenuFlat, forward) > RecenterAngle
            || Mathf.Abs(toMenu.y) > 0.5f
            || toMenuFlat.magnitude > MenuDistance * 1.5f;

        if (needsRecenter)
        {
            // Si hay una pared delante, el menu se acerca para no quedar detras de ella.
            float distance = MenuDistance;
            if (Physics.Raycast(head.position, forward, out RaycastHit hit, MenuDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(MinDistance, hit.distance - 0.05f);
            }
            menu.TargetPosition = head.position + forward * distance;
            menu.TargetRotation = Quaternion.LookRotation(forward, Vector3.up);
            menu.TargetScale = CanvasWidthMeters * (distance / MenuDistance) / CanvasWidthPixels;
        }

        Transform t = menu.Canvas.transform;
        if (!menu.Placed)
        {
            t.SetPositionAndRotation(menu.TargetPosition, menu.TargetRotation);
            t.localScale = Vector3.one * menu.TargetScale;
            menu.Placed = true;
            return;
        }

        float k = 1f - Mathf.Exp(-FollowSpeed * Time.unscaledDeltaTime);
        t.SetPositionAndRotation(Vector3.Lerp(t.position, menu.TargetPosition, k),
            Quaternion.Slerp(t.rotation, menu.TargetRotation, k));
        t.localScale = Vector3.one * Mathf.Lerp(t.localScale.x, menu.TargetScale, k);
    }

    // ---------------------------------------------------------------- Puntero

    void UpdatePointer(Camera cam)
    {
        bool anyMenu = false;
        foreach (MenuCanvas menu in menus)
        {
            if (menu.Canvas.isActiveAndEnabled) { anyMenu = true; break; }
        }
        if (!anyMenu)
        {
            SetHovered(null);
            pressed = null;
            ShowLaser(false, Vector3.zero, Vector3.zero);
            return;
        }

        bool hasController = TryGetControllerRay(cam, out Ray ray, out InputDevice controller);
        if (!hasController) ray = new Ray(cam.transform.position, cam.transform.forward);

        GameObject target = null;
        float hitDistance = LaserLength;
        if (RaycastMenus(ray, out Canvas canvas, out Vector3 point, out float distance))
        {
            hitDistance = distance;
            target = FindSelectable(canvas, point);
        }

        SetHovered(target);
        if (hasController) ShowLaser(true, ray.origin, ray.GetPoint(hitDistance));
        else ShowLaser(false, Vector3.zero, Vector3.zero);

        bool buttonDown = hasController ? IsSelectPressed(controller) : IsAnySelectPressed();
        if (buttonDown && !buttonWasDown) PressHovered();
        if (!buttonDown && buttonWasDown) ReleasePressed();
        buttonWasDown = buttonDown;
    }

    // Rayo del control derecho (o del izquierdo si no esta el derecho), en coordenadas del
    // mundo. Se calcula relativo a la cabeza y se aplica a la camara, asi funciona aunque
    // la camara este dentro de otro objeto (como el Player).
    bool TryGetControllerRay(Camera cam, out Ray ray, out InputDevice controller)
    {
        ray = default;
        controller = default;
        if (!VRHeadTracking.TryGetHeadPose(out Vector3 headPosition, out Quaternion headRotation)) return false;
        if (!TryGetController(InputDeviceCharacteristics.Right, out controller)
            && !TryGetController(InputDeviceCharacteristics.Left, out controller)) return false;
        if (!controller.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position)
            || !controller.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation)) return false;

        Quaternion toHead = Quaternion.Inverse(headRotation);
        Vector3 localPosition = toHead * (position - headPosition);
        Quaternion localRotation = toHead * rotation;
        Transform camT = cam.transform;
        ray = new Ray(camT.position + camT.rotation * localPosition, camT.rotation * localRotation * Vector3.forward);
        return true;
    }

    bool TryGetController(InputDeviceCharacteristics side, out InputDevice controller)
    {
        InputDevices.GetDevicesWithCharacteristics(
            InputDeviceCharacteristics.Controller | InputDeviceCharacteristics.TrackedDevice | side, devices);
        foreach (InputDevice device in devices)
        {
            if (device.isValid && (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked))
            {
                controller = device;
                return true;
            }
        }
        controller = default;
        return false;
    }

    static bool IsSelectPressed(InputDevice device)
    {
        return (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger)
            || (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary) && primary);
    }

    bool IsAnySelectPressed()
    {
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, devices);
        foreach (InputDevice device in devices)
        {
            if (IsSelectPressed(device)) return true;
        }
        return false;
    }

    // El menu mas cercano que cruza el rayo.
    bool RaycastMenus(Ray ray, out Canvas hitCanvas, out Vector3 hitPoint, out float hitDistance)
    {
        hitCanvas = null;
        hitPoint = Vector3.zero;
        hitDistance = float.MaxValue;
        foreach (MenuCanvas menu in menus)
        {
            Canvas canvas = menu.Canvas;
            if (!canvas.isActiveAndEnabled) continue;
            RectTransform rect = (RectTransform)canvas.transform;
            Plane plane = new Plane(rect.forward, rect.position);
            if (!plane.Raycast(ray, out float enter) || enter <= 0f || enter >= hitDistance) continue;

            Vector3 point = ray.GetPoint(enter);
            if (!rect.rect.Contains(rect.InverseTransformPoint(point))) continue;
            hitCanvas = canvas;
            hitPoint = point;
            hitDistance = enter;
        }
        return hitCanvas != null;
    }

    // El boton bajo el punto; si se solapan, el que se dibuja encima (el ultimo).
    GameObject FindSelectable(Canvas canvas, Vector3 point)
    {
        canvas.GetComponentsInChildren(selectables);
        for (int i = selectables.Count - 1; i >= 0; i--)
        {
            Selectable selectable = selectables[i];
            if (!selectable.isActiveAndEnabled || !selectable.IsInteractable()) continue;
            RectTransform rect = (RectTransform)selectable.transform;
            if (rect.rect.Contains(rect.InverseTransformPoint(point))) return selectable.gameObject;
        }
        return null;
    }

    // ---------------------------------------------------------------- Eventos de UI

    static PointerEventData NewPointerData()
    {
        return new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
    }

    void SetHovered(GameObject target)
    {
        if (target == hovered) return;
        PointerEventData data = NewPointerData();
        if (hovered != null) ExecuteEvents.Execute(hovered, data, ExecuteEvents.pointerExitHandler);
        hovered = target;
        if (hovered != null) ExecuteEvents.Execute(hovered, data, ExecuteEvents.pointerEnterHandler);
    }

    void PressHovered()
    {
        pressed = hovered;
        if (pressed != null) ExecuteEvents.Execute(pressed, NewPointerData(), ExecuteEvents.pointerDownHandler);
    }

    void ReleasePressed()
    {
        if (pressed == null) return;
        GameObject target = pressed;
        pressed = null;
        PointerEventData data = NewPointerData();
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
        // El clic puede cargar otra escena, por eso va al final.
        if (target == hovered) ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
    }

    // ---------------------------------------------------------------- Laser

    void ShowLaser(bool visible, Vector3 from, Vector3 to)
    {
        if (!visible)
        {
            if (laser != null) laser.enabled = false;
            return;
        }

        if (laser == null)
        {
            GameObject go = new GameObject("VRMenuLaser");
            go.transform.SetParent(transform, false);
            laser = go.AddComponent<LineRenderer>();
            laser.useWorldSpace = true;
            laser.positionCount = 2;
            laser.startWidth = LaserWidth;
            laser.endWidth = LaserWidth;
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.receiveShadows = false;
            laser.material = new Material(Shader.Find("Sprites/Default"));
            laser.startColor = new Color(0.4f, 0.8f, 1f, 0.9f);
            laser.endColor = new Color(0.4f, 0.8f, 1f, 0.3f);
        }

        laser.enabled = true;
        laser.SetPosition(0, from);
        laser.SetPosition(1, to);
    }
}
