using System.Collections;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Agente que calcula la ruta con BFS y la recorre celda por celda.
//
// Base comun de Navigation (Facil), Navigation1 (Medio) y Navigation2 (Dificil), que
// solo indican de que laberinto leer la matriz.
//
// Visualizacion: con "Show Search" activado en el Inspector, el agente espera a que se
// muestre la exploracion del BFS antes de moverse. Las celdas exploradas se dibujan como
// Gizmos (de azul a amarillo segun el orden de visita) y la ruta final en verde. Se ven
// mejor en la vista Scene desde arriba, o en la vista Game con el boton Gizmos activado.
public abstract class MazeBfsAgent : MonoBehaviour
{
    public Transform goal; // El objetivo

    [Header("Visualizacion de la busqueda BFS")]
    public bool showSearch = false;
    public float searchCellsPerSecond = 300f;

    // Mismos valores que la version original, para no alterar los tiempos del agente.
    const float MoveSpeed = 3f;
    const float ArrivalThreshold = 0.1f;

    protected abstract int[,] Maze { get; }
    protected abstract Vector2 CellSize { get; }

    MazePathfinder.Result search;
    int revealedCells;
    bool searchFinished;

    protected virtual void Start()
    {
        StartCoroutine(Run());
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
            float revealed = 0f;
            while (revealedCells < visited)
            {
                revealed += Mathf.Max(1f, searchCellsPerSecond) * Time.deltaTime;
                revealedCells = Mathf.Min(visited, Mathf.FloorToInt(revealed));
                yield return null;
            }
        }
        revealedCells = visited;
        searchFinished = true;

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

    static Vector2Int WorldToCell(Vector3 position, Vector2 cellSize)
    {
        return new Vector2Int(Mathf.RoundToInt(position.x / cellSize.x), Mathf.RoundToInt(position.z / cellSize.y));
    }

    protected virtual void OnDrawGizmos()
    {
        if (search == null) return;

        Vector2 cellSize = CellSize;
        Vector3 tileSize = new Vector3(cellSize.x * 0.9f, 0.05f, cellSize.y * 0.9f);
        int total = Mathf.Max(1, search.VisitOrder.Count - 1);

        // Celdas exploradas: azul las primeras, amarillo las ultimas.
        for (int i = 0; i < revealedCells; i++)
        {
            Vector2Int cell = search.VisitOrder[i];
            Gizmos.color = Color.Lerp(new Color(0.2f, 0.4f, 1f), new Color(1f, 0.85f, 0.1f), (float)i / total);
            Gizmos.DrawCube(new Vector3(cell.x * cellSize.x, 0.05f, cell.y * cellSize.y), tileSize);
        }

        // Ruta final, un poco mas alta para que se vea sobre las celdas exploradas.
        if (searchFinished && search.Path != null)
        {
            Gizmos.color = Color.green;
            Vector3 pathSize = new Vector3(cellSize.x * 0.6f, 0.1f, cellSize.y * 0.6f);
            foreach (Vector2Int cell in search.Path)
            {
                Gizmos.DrawCube(new Vector3(cell.x * cellSize.x, 0.15f, cell.y * cellSize.y), pathSize);
            }
        }
    }
}
