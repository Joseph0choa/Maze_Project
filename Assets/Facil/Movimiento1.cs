// Agente BFS del laberinto Facil. La logica esta en MazeBfsAgent y MazePathfinder.
public class Navigation : MazeBfsAgent
{
    public MazeOptimization mazeGenerator; // Referencia a la generacion del laberinto

    protected override int[,] Maze => mazeGenerator.maze;
    protected override UnityEngine.Vector2 CellSize => mazeGenerator.cellSize;
}
