using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

// Agente que calcula la ruta con BFS y la recorre celda por celda.
//
// Base comun de Navigation (Facil), Navigation1 (Medio) y Navigation2 (Dificil), que
// solo indican de que laberinto leer la matriz.
//
// Visualizacion: con "Show Search" activado en el Inspector, al dar Play la camara pasa
// a una vista aerea y se ve como el BFS explora el laberinto (celdas de azul a amarillo
// segun el orden de visita) y luego la ruta final en verde. Despues vuelve la camara del
// jugador y el agente empieza a moverse. Con la tecla V se alterna la vista aerea.
public abstract class MazeBfsAgent : MonoBehaviour
{
    public Transform goal; // El objetivo

    [Header("Visualizacion de la busqueda BFS")]
    public bool showSearch = false;
    public float searchCellsPerSecond = 300f;
    public float pathDisplaySeconds = 2f;
    public KeyCode overheadViewKey = KeyCode.V;

    // Velocidad del agente (unidades por segundo) y distancia para dar una celda por alcanzada.
    const float MoveSpeed = 3f;
    const float ArrivalThreshold = 0.1f;

    static readonly Color FirstVisitedColor = new Color(0.2f, 0.45f, 1f);
    static readonly Color LastVisitedColor = new Color(1f, 0.85f, 0.1f);
    static readonly Color PathColor = new Color(0.2f, 0.85f, 0.2f);

    protected abstract int[,] Maze { get; }
    protected abstract Vector2 CellSize { get; }

    MazePathfinder.Result search;
    Mesh visitedMesh;
    GameObject pathObject;
    Camera overheadCamera;

    protected virtual void Start()
    {
        StartCoroutine(Run());
    }

    protected virtual void Update()
    {
        if (overheadCamera != null && Input.GetKeyDown(overheadViewKey))
        {
            overheadCamera.enabled = !overheadCamera.enabled;
        }
    }

    IEnumerator Run()
    {
        Vector2 cellSize = CellSize;
        Vector2Int startCell = WorldToCell(transform.position, cellSize);
        Vector2Int goalCell = WorldToCell(goal.position, cellSize);

        Stopwatch stopwatch = Stopwatch.StartNew();
        search = MazePathfinder.FindPath(Maze, startCell, goalCell);
        stopwatch.Stop();

        int visited = search.VisitOrder.Count;
        if (search.Path == null)
        {
            Debug.LogWarning($"BFS: no se encontro un camino de {startCell} a {goalCell} ({visited} celdas exploradas).");
        }
        else
        {
            Debug.Log($"BFS: ruta de {search.Path.Count} celdas, {visited} celdas exploradas en {stopwatch.Elapsed.TotalMilliseconds:F1} ms.");
        }

        if (showSearch)
        {
            yield return ShowSearch(cellSize);
        }

        if (search.Path == null) yield break;

        // Recorre la ruta pasando por el centro de cada celda.
        float y = transform.position.y;
        float startTime = Time.time;
        foreach (Vector2Int cell in search.Path)
        {
            Vector3 target = new Vector3(cell.x * cellSize.x, y, cell.y * cellSize.y);
            while (Vector3.Distance(transform.position, target) > ArrivalThreshold)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, Time.deltaTime * MoveSpeed);
                yield return null; // Espera un frame
            }
        }

        Debug.Log($"Agente ha llegado al objetivo en {Time.time - startTime:F2} s.");
    }

    // ---------------------------------------------------------------- Visualizacion

    IEnumerator ShowSearch(Vector2 cellSize)
    {
        Debug.Log($"BFS: mostrando la busqueda. Pulsa {overheadViewKey} para alternar la vista aerea.");

        GameObject root = new GameObject("BfsVisualization");
        Material material = CreateVertexColorMaterial();
        visitedMesh = BuildVisitedMesh(cellSize);
        CreateMeshObject("VisitedCells", visitedMesh, material, root.transform);
        if (search.Path != null)
        {
            pathObject = CreateMeshObject("Path", BuildPathMesh(cellSize), material, root.transform);
            pathObject.SetActive(false);
        }

        CreateOverheadCamera(cellSize);

        // Revela las celdas en el orden en que el BFS las visito.
        int visited = search.VisitOrder.Count;
        float revealed = 0f;
        int shown = 0;
        while (shown < visited)
        {
            revealed += Mathf.Max(1f, searchCellsPerSecond) * Time.deltaTime;
            shown = Mathf.Min(visited, Mathf.FloorToInt(revealed));
            SetRevealedCells(shown);
            yield return null;
        }

        if (pathObject != null) pathObject.SetActive(true);
        yield return new WaitForSeconds(pathDisplaySeconds);

        // Vuelve la camara del jugador; la vista aerea sigue disponible con la tecla.
        overheadCamera.enabled = false;
    }

    // Un quad por celda visitada, en orden de visita, con color segun ese orden.
    Mesh BuildVisitedMesh(Vector2 cellSize)
    {
        List<Vector2Int> cells = search.VisitOrder;
        List<Vector3> vertices = new List<Vector3>(cells.Count * 4);
        List<Color> colors = new List<Color>(cells.Count * 4);
        List<int> triangles = new List<int>(cells.Count * 6);
        int last = Mathf.Max(1, cells.Count - 1);

        for (int i = 0; i < cells.Count; i++)
        {
            Color color = Color.Lerp(FirstVisitedColor, LastVisitedColor, (float)i / last);
            AddCellQuad(cells[i], cellSize, 0.9f, 0.03f, color, vertices, colors, triangles);
        }

        Mesh mesh = CreateMesh("BfsVisitedCells", vertices, colors, triangles);
        SetRevealedCells(mesh, 0);
        return mesh;
    }

    Mesh BuildPathMesh(Vector2 cellSize)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> triangles = new List<int>();
        foreach (Vector2Int cell in search.Path)
        {
            AddCellQuad(cell, cellSize, 0.6f, 0.06f, PathColor, vertices, colors, triangles);
        }
        return CreateMesh("BfsPath", vertices, colors, triangles);
    }

    static void AddCellQuad(Vector2Int cell, Vector2 cellSize, float fill, float height, Color color,
        List<Vector3> vertices, List<Color> colors, List<int> triangles)
    {
        float cx = cell.x * cellSize.x;
        float cz = cell.y * cellSize.y;
        float hx = cellSize.x * fill * 0.5f;
        float hz = cellSize.y * fill * 0.5f;

        int i = vertices.Count;
        vertices.Add(new Vector3(cx - hx, height, cz - hz));
        vertices.Add(new Vector3(cx - hx, height, cz + hz));
        vertices.Add(new Vector3(cx + hx, height, cz + hz));
        vertices.Add(new Vector3(cx + hx, height, cz - hz));
        for (int k = 0; k < 4; k++) colors.Add(color);

        // Orden horario visto desde arriba: la cara visible apunta hacia +Y.
        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
    }

    static Mesh CreateMesh(string name, List<Vector3> vertices, List<Color> colors, List<int> triangles)
    {
        Mesh mesh = new Mesh { name = name };
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    void SetRevealedCells(int count)
    {
        SetRevealedCells(visitedMesh, count);
    }

    // Dibuja solo las primeras "count" celdas sin reconstruir la malla.
    static void SetRevealedCells(Mesh mesh, int count)
    {
        SubMeshDescriptor subMesh = mesh.GetSubMesh(0);
        subMesh.indexCount = count * 6;
        mesh.SetSubMesh(0, subMesh, MeshUpdateFlags.DontRecalculateBounds);
    }

    static GameObject CreateMeshObject(string name, Mesh mesh, Material material, Transform parent)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return child;
    }

    static Material CreateVertexColorMaterial()
    {
        // Sprites/Default es un shader sin iluminacion que usa los colores de los vertices.
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        return new Material(shader);
    }

    void CreateOverheadCamera(Vector2 cellSize)
    {
        int rows = Maze.GetLength(0);
        int columns = Maze.GetLength(1);
        float width = rows * cellSize.x;     // Eje X del mundo (horizontal en pantalla)
        float height = columns * cellSize.y; // Eje Z del mundo (vertical en pantalla)

        GameObject cameraObject = new GameObject("BfsOverheadCamera");
        cameraObject.transform.position = new Vector3((rows - 1) * cellSize.x * 0.5f, 100f, (columns - 1) * cellSize.y * 0.5f);
        cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // Mirando hacia abajo

        overheadCamera = cameraObject.AddComponent<Camera>();
        overheadCamera.orthographic = true;
        overheadCamera.orthographicSize = Mathf.Max(height, width / overheadCamera.aspect) * 0.5f * 1.05f;
        overheadCamera.nearClipPlane = 1f;
        overheadCamera.farClipPlane = 200f;
        // Se dibuja encima de todas las camaras de la escena mientras esta activa
        // (las escenas tienen dos: "Main Camera" con depth -1 y la del jugador con 0).
        float maxDepth = 0f;
        foreach (Camera sceneCamera in Camera.allCameras)
        {
            if (sceneCamera != overheadCamera) maxDepth = Mathf.Max(maxDepth, sceneCamera.depth);
        }
        overheadCamera.depth = maxDepth + 1f;
    }

    static Vector2Int WorldToCell(Vector3 position, Vector2 cellSize)
    {
        return new Vector2Int(Mathf.RoundToInt(position.x / cellSize.x), Mathf.RoundToInt(position.z / cellSize.y));
    }
}
