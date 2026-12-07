using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// Hace que la camara que se ve en las gafas siga los movimientos de la cabeza.
//
// Unity solo aplica el seguimiento de la cabeza automaticamente a la camara con la
// etiqueta "MainCamera". En los laberintos, la camara que se ve es "Camera", dentro de
// Player, asi que al girar la cabeza la vista no cambiaba. Este script le aplica la
// rotacion (y un poco de movimiento) de la cabeza a esa camara.
//
// - Al empezar cada escena, la direccion en la que mira el jugador se toma como el frente
//   de la camara, asi siempre se empieza mirando hacia donde se diseno la escena.
// - El movimiento fisico de la cabeza se limita a HeadMoveLimit metros para que no se
//   pueda atravesar las paredes caminando en la habitacion; para avanzar se usa el joystick.
//
// Se crea solo al iniciar el juego y en el PC, sin gafas, no hace nada.
public class VRHeadTracking : MonoBehaviour
{
    const float HeadMoveLimit = 0.25f;

    // Camara que se ve en las gafas, o null si no hay gafas activas.
    public static Camera ViewCamera { get; private set; }

    static VRHeadTracking instance;

    Camera trackedCamera;
    Vector3 baseLocalPosition;
    Quaternion baseLocalYaw;
    bool hasReference;
    Quaternion yawCorrection;
    Vector3 referencePosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateInstance()
    {
        if (instance != null) return;
        GameObject go = new GameObject("VRHeadTracking");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VRHeadTracking>();
        Application.onBeforeRender += instance.ApplyHeadPose;
        SceneManager.sceneLoaded += (scene, mode) => instance.trackedCamera = null;
    }

    void OnDestroy()
    {
        Application.onBeforeRender -= ApplyHeadPose;
    }

    // En LateUpdate para que se aplique despues de los scripts del jugador, y otra vez
    // justo antes de dibujar con la pose mas reciente.
    void LateUpdate()
    {
        ApplyHeadPose();
    }

    void ApplyHeadPose()
    {
        if (!XRSettings.isDeviceActive)
        {
            ViewCamera = null;
            return;
        }

        Camera cam = FindViewCamera();
        if (cam == null) return;
        Transform t = cam.transform;

        if (cam != trackedCamera)
        {
            trackedCamera = cam;
            baseLocalPosition = t.localPosition;
            baseLocalYaw = Quaternion.Euler(0f, t.localEulerAngles.y, 0f); // Sin inclinacion
            hasReference = false;
        }
        ViewCamera = cam;

        if (!TryGetHeadPose(out Vector3 headPosition, out Quaternion headRotation)) return;

        if (!hasReference)
        {
            // La orientacion actual de la cabeza pasa a ser el frente de la camara.
            yawCorrection = Quaternion.Inverse(Quaternion.Euler(0f, headRotation.eulerAngles.y, 0f));
            referencePosition = headPosition;
            hasReference = true;
        }

        Transform parent = t.parent;
        Quaternion parentRotation = parent != null ? parent.rotation : Quaternion.identity;
        Vector3 anchor = parent != null ? parent.TransformPoint(baseLocalPosition) : baseLocalPosition;
        Quaternion frame = parentRotation * baseLocalYaw * yawCorrection;

        Vector3 offset = Vector3.ClampMagnitude(headPosition - referencePosition, HeadMoveLimit);
        t.SetPositionAndRotation(anchor + frame * offset, frame * headRotation);
    }

    // La camara que se ve en las gafas: la de mayor depth que dibuja en pantalla.
    public static Camera FindViewCamera()
    {
        Camera best = null;
        foreach (Camera cam in Camera.allCameras)
        {
            if (cam.targetTexture != null || cam.stereoTargetEye == StereoTargetEyeMask.None) continue;
            if (best == null || cam.depth > best.depth) best = cam;
        }
        return best != null ? best : Camera.main;
    }

    public static bool TryGetHeadPose(out Vector3 position, out Quaternion rotation)
    {
        InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        rotation = Quaternion.identity;
        position = Vector3.zero;
        if (!head.isValid) return false;
        bool hasPosition = head.TryGetFeatureValue(CommonUsages.centerEyePosition, out position)
            || head.TryGetFeatureValue(CommonUsages.devicePosition, out position);
        bool hasRotation = head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation)
            || head.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation);
        return hasPosition && hasRotation;
    }
}
