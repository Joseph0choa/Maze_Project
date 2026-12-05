// Agente BFS del laberinto Medio. La logica esta en MazeBfsAgent y MazePathfinder.
public class Navigation1 : MazeBfsAgent
{
    public MazeOptimization1 mazeGenerator; // Referencia a la generacion del laberinto

    protected override int[,] Maze => mazeGenerator.maze;
    protected override UnityEngine.Vector2 CellSize => mazeGenerator.cellSize;
}
