// Agente BFS del laberinto Dificil. La logica esta en MazeBfsAgent y MazePathfinder.
public class Navigation2 : MazeBfsAgent
{
    public MazeOptimization2 mazeGenerator; // Referencia a la generacion del laberinto

    protected override int[,] Maze => mazeGenerator.maze;
    protected override UnityEngine.Vector2 CellSize => mazeGenerator.cellSize;
}
