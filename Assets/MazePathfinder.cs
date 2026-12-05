using System.Collections.Generic;
using UnityEngine;

// Busqueda por anchura (BFS) sobre la matriz del laberinto (0 = pasillo, 1 = pared).
//
// Trabaja con indices enteros de celda en lugar de Vector3, asi que una busqueda en
// el laberinto Dificil (200 x 200) tarda pocos milisegundos. Explora los vecinos en
// el mismo orden que la version original (+X, -X, +Z, -Z), por lo que encuentra
// exactamente la misma ruta.
public static class MazePathfinder
{
    public class Result
    {
        // Celdas en el orden en que el BFS las saco de la cola (para visualizarlo).
        public readonly List<Vector2Int> VisitOrder = new List<Vector2Int>();
        // Ruta desde la celda inicial hasta la meta, o null si no hay camino.
        public List<Vector2Int> Path;
    }

    static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0),  // Derecha (+X)
        new Vector2Int(-1, 0), // Izquierda (-X)
        new Vector2Int(0, 1),  // Arriba (+Z)
        new Vector2Int(0, -1)  // Abajo (-Z)
    };

    public static Result FindPath(int[,] maze, Vector2Int start, Vector2Int goal)
    {
        Result result = new Result();
        int rows = maze.GetLength(0);
        int columns = maze.GetLength(1);

        if (!IsInside(start, rows, columns) || !IsInside(goal, rows, columns)) return result;

        // parent[i] = celda desde la que se llego a i; -1 = no visitada.
        int[] parent = new int[rows * columns];
        for (int i = 0; i < parent.Length; i++) parent[i] = -1;

        int startIndex = start.x * columns + start.y;
        int goalIndex = goal.x * columns + goal.y;
        parent[startIndex] = startIndex;

        Queue<int> queue = new Queue<int>();
        queue.Enqueue(startIndex);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            int x = current / columns;
            int y = current % columns;
            result.VisitOrder.Add(new Vector2Int(x, y));

            if (current == goalIndex)
            {
                result.Path = BuildPath(parent, current, columns);
                return result;
            }

            foreach (Vector2Int direction in Directions)
            {
                int nx = x + direction.x;
                int ny = y + direction.y;
                if (nx < 0 || nx >= rows || ny < 0 || ny >= columns) continue;
                if (maze[nx, ny] != 0) continue; // Pared

                int neighbor = nx * columns + ny;
                if (parent[neighbor] != -1) continue; // Ya visitada

                parent[neighbor] = current;
                queue.Enqueue(neighbor);
            }
        }

        return result; // No hay camino
    }

    static List<Vector2Int> BuildPath(int[] parent, int goalIndex, int columns)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        int index = goalIndex;
        while (true)
        {
            path.Add(new Vector2Int(index / columns, index % columns));
            if (parent[index] == index) break; // Celda inicial
            index = parent[index];
        }
        path.Reverse();
        return path;
    }

    static bool IsInside(Vector2Int cell, int rows, int columns)
    {
        return cell.x >= 0 && cell.x < rows && cell.y >= 0 && cell.y < columns;
    }
}
