using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Genera la geometria del laberinto (paredes y piso) a partir de la matriz.
//
// - Piso: un unico quad (2 triangulos) con un BoxCollider. Antes se colocaba un Plane
//   de Unity (10x10 unidades, 200 triangulos) en cada celda transitable, lo que sumaba
//   millones de triangulos superpuestos en Medio y Dificil.
// - Paredes: solo se crean las caras visibles. Se omiten las caras que tocan otra pared
//   y la cara inferior (queda bajo el piso), y las caras contiguas del mismo plano se
//   unen en un solo rectangulo.
// - Todo se crea dentro de un objeto "GeneratedMaze", que se borra completo antes de
//   regenerar. Antes Medio y Dificil no encontraban sus paredes ("CombinedWalls_0".."_8")
//   al limpiar y el laberinto quedaba duplicado al pasar del editor a Play.
public static class MazeBuilder
{
    public const string RootName = "GeneratedMaze";
    const string MeshPrefix = RootName + "_";

    // Nombres que usaban las versiones anteriores de los scripts.
    static readonly string[] LegacyNames = { "CombinedWalls", "CombinedFloors" };
    const int LegacyChunkCount = 9;

    // El Plane anterior media 10x10, asi que el piso sobresalia 5 unidades mas alla
    // de las celdas del borde. Se conserva ese margen para no dejar huecos.
    const float FloorMargin = 5f;
    // Unidades que cubre una repeticion de la textura del piso (igual que el Plane).
    const float FloorTextureTileSize = 10f;
    // Grosor del BoxCollider del piso, hacia abajo desde y = 0.
    const float FloorColliderThickness = 1f;

    const float Epsilon = 0.0001f;

    public static void Rebuild(int[,] maze, Vector2 cellSize, Vector3 wallScale,
        Material wallMaterial, Material floorMaterial, int wallChunksPerSide)
    {
        DestroyGenerated();

        GameObject root = new GameObject(RootName);
        root.isStatic = true;

        BuildWalls(maze, cellSize, wallScale, wallMaterial, wallChunksPerSide, root.transform);
        BuildFloor(maze.GetLength(0), maze.GetLength(1), cellSize, floorMaterial, root.transform);

        MarkAsNotSaved(root);
    }

    // El laberinto se regenera al cargar la escena, asi que no debe guardarse dentro
    // del archivo .unity cuando se guarda la escena en el editor (Ctrl+S).
    static void MarkAsNotSaved(GameObject root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.hideFlags = HideFlags.DontSaveInEditor;

            MeshFilter filter = child.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                filter.sharedMesh.hideFlags = HideFlags.DontSaveInEditor;
            }
        }
    }

    public static void DestroyGenerated()
    {
        DestroyAllNamed(RootName);

        foreach (string name in LegacyNames)
        {
            DestroyAllNamed(name);
            for (int i = 0; i < LegacyChunkCount; i++)
            {
                DestroyAllNamed(name + "_" + i);
            }
        }
    }

    static void DestroyAllNamed(string name)
    {
        // Limite de iteraciones por si Unity no permite destruir algun objeto.
        for (int i = 0; i < 64; i++)
        {
            GameObject target = GameObject.Find(name);
            if (target == null) return;

            // Liberar tambien las mallas generadas para que no se acumulen en el editor.
            foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh != null && mesh.name.StartsWith(MeshPrefix, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            }

            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    // ---------------------------------------------------------------- Paredes

    static void BuildWalls(int[,] maze, Vector2 cellSize, Vector3 wallScale, Material material,
        int chunksPerSide, Transform parent)
    {
        int rows = maze.GetLength(0);
        int columns = maze.GetLength(1);
        chunksPerSide = Mathf.Max(1, chunksPerSide);

        // Solo se pueden omitir las caras compartidas si las paredes vecinas se tocan.
        bool wallsTouch = wallScale.x >= cellSize.x - Epsilon && wallScale.z >= cellSize.y - Epsilon;

        // Las paredes se dividen en bloques de n x n celdas para que Unity descarte
        // los bloques que quedan fuera de la camara o de las sombras.
        for (int chunkRow = 0; chunkRow < chunksPerSide; chunkRow++)
        {
            for (int chunkColumn = 0; chunkColumn < chunksPerSide; chunkColumn++)
            {
                RectInt cells = new RectInt(
                    rows * chunkRow / chunksPerSide,
                    columns * chunkColumn / chunksPerSide,
                    rows * (chunkRow + 1) / chunksPerSide - rows * chunkRow / chunksPerSide,
                    columns * (chunkColumn + 1) / chunksPerSide - columns * chunkColumn / chunksPerSide);

                QuadMeshBuilder builder = new QuadMeshBuilder();
                if (wallsTouch)
                {
                    AddVisibleWallFaces(builder, maze, cells, cellSize, wallScale);
                }
                else
                {
                    AddWallCubes(builder, maze, cells, cellSize, wallScale);
                }

                if (builder.IsEmpty) continue;

                string name = "Walls_" + chunkRow + "_" + chunkColumn;
                Mesh mesh = builder.ToMesh(MeshPrefix + name);

                GameObject chunk = CreateChild(name, mesh, material, parent);
                chunk.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }
    }

    // La celda (x, y) de la matriz ocupa el centro (x * cellSize.x, 0, y * cellSize.y).
    static void AddVisibleWallFaces(QuadMeshBuilder builder, int[,] maze, RectInt cells,
        Vector2 cellSize, Vector3 wallScale)
    {
        float halfX = wallScale.x * 0.5f;
        float halfZ = wallScale.z * 0.5f;
        float bottom = -wallScale.y * 0.5f;
        float top = wallScale.y * 0.5f;

        // Recorridos a lo largo del eje Z, fila por fila: techo y caras +X / -X.
        for (int x = cells.xMin; x < cells.xMax; x++)
        {
            float minX = x * cellSize.x - halfX;
            float maxX = x * cellSize.x + halfX;

            ForEachRun(cells.yMin, cells.yMax, y => IsWall(maze, x, y), (first, last) =>
            {
                float minZ = first * cellSize.y - halfZ;
                float maxZ = last * cellSize.y + halfZ;
                builder.AddQuad(
                    new Vector3(minX, top, minZ), new Vector3(minX, top, maxZ),
                    new Vector3(maxX, top, maxZ), new Vector3(maxX, top, minZ),
                    Vector3.up);
            });

            ForEachRun(cells.yMin, cells.yMax, y => IsWall(maze, x, y) && !IsWall(maze, x + 1, y), (first, last) =>
            {
                float minZ = first * cellSize.y - halfZ;
                float maxZ = last * cellSize.y + halfZ;
                builder.AddQuad(
                    new Vector3(maxX, bottom, minZ), new Vector3(maxX, top, minZ),
                    new Vector3(maxX, top, maxZ), new Vector3(maxX, bottom, maxZ),
                    Vector3.right);
            });

            ForEachRun(cells.yMin, cells.yMax, y => IsWall(maze, x, y) && !IsWall(maze, x - 1, y), (first, last) =>
            {
                float minZ = first * cellSize.y - halfZ;
                float maxZ = last * cellSize.y + halfZ;
                builder.AddQuad(
                    new Vector3(minX, bottom, minZ), new Vector3(minX, top, minZ),
                    new Vector3(minX, top, maxZ), new Vector3(minX, bottom, maxZ),
                    Vector3.left);
            });
        }

        // Recorridos a lo largo del eje X, columna por columna: caras +Z / -Z.
        for (int y = cells.yMin; y < cells.yMax; y++)
        {
            float minZ = y * cellSize.y - halfZ;
            float maxZ = y * cellSize.y + halfZ;

            ForEachRun(cells.xMin, cells.xMax, x => IsWall(maze, x, y) && !IsWall(maze, x, y + 1), (first, last) =>
            {
                float minX = first * cellSize.x - halfX;
                float maxX = last * cellSize.x + halfX;
                builder.AddQuad(
                    new Vector3(minX, bottom, maxZ), new Vector3(minX, top, maxZ),
                    new Vector3(maxX, top, maxZ), new Vector3(maxX, bottom, maxZ),
                    Vector3.forward);
            });

            ForEachRun(cells.xMin, cells.xMax, x => IsWall(maze, x, y) && !IsWall(maze, x, y - 1), (first, last) =>
            {
                float minX = first * cellSize.x - halfX;
                float maxX = last * cellSize.x + halfX;
                builder.AddQuad(
                    new Vector3(minX, bottom, minZ), new Vector3(minX, top, minZ),
                    new Vector3(maxX, top, minZ), new Vector3(maxX, bottom, minZ),
                    Vector3.back);
            });
        }
    }

    // Respaldo cuando las paredes no llenan la celda (wallScale menor que cellSize):
    // un cubo completo por pared, igual que la version anterior.
    static void AddWallCubes(QuadMeshBuilder builder, int[,] maze, RectInt cells,
        Vector2 cellSize, Vector3 wallScale)
    {
        Vector3 half = wallScale * 0.5f;
        for (int x = cells.xMin; x < cells.xMax; x++)
        {
            for (int y = cells.yMin; y < cells.yMax; y++)
            {
                if (!IsWall(maze, x, y)) continue;

                Vector3 center = new Vector3(x * cellSize.x, 0f, y * cellSize.y);
                Vector3 min = center - half;
                Vector3 max = center + half;

                builder.AddQuad(new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z),
                    new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), Vector3.up);
                builder.AddQuad(new Vector3(min.x, min.y, min.z), new Vector3(min.x, min.y, max.z),
                    new Vector3(max.x, min.y, max.z), new Vector3(max.x, min.y, min.z), Vector3.down);
                builder.AddQuad(new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z),
                    new Vector3(max.x, max.y, max.z), new Vector3(max.x, min.y, max.z), Vector3.right);
                builder.AddQuad(new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z),
                    new Vector3(min.x, max.y, max.z), new Vector3(min.x, min.y, max.z), Vector3.left);
                builder.AddQuad(new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z),
                    new Vector3(max.x, max.y, max.z), new Vector3(max.x, min.y, max.z), Vector3.forward);
                builder.AddQuad(new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z),
                    new Vector3(max.x, max.y, min.z), new Vector3(max.x, min.y, min.z), Vector3.back);
            }
        }
    }

    static bool IsWall(int[,] maze, int x, int y)
    {
        // Fuera de la matriz no hay pared, asi que el borde exterior tambien se dibuja.
        return x >= 0 && x < maze.GetLength(0) && y >= 0 && y < maze.GetLength(1) && maze[x, y] == 1;
    }

    // Llama a emit(primero, ultimo) por cada tramo consecutivo de indices que cumplen include.
    static void ForEachRun(int start, int end, Func<int, bool> include, Action<int, int> emit)
    {
        int i = start;
        while (i < end)
        {
            if (!include(i))
            {
                i++;
                continue;
            }

            int first = i;
            while (i < end && include(i)) i++;
            emit(first, i - 1);
        }
    }

    // ---------------------------------------------------------------- Piso

    static void BuildFloor(int rows, int columns, Vector2 cellSize, Material material, Transform parent)
    {
        float minX = -FloorMargin;
        float minZ = -FloorMargin;
        float maxX = (rows - 1) * cellSize.x + FloorMargin;
        float maxZ = (columns - 1) * cellSize.y + FloorMargin;
        float sizeX = maxX - minX;
        float sizeZ = maxZ - minZ;

        Mesh mesh = new Mesh { name = MeshPrefix + "Floor" };
        mesh.vertices = new Vector3[]
        {
            new Vector3(minX, 0f, minZ),
            new Vector3(minX, 0f, maxZ),
            new Vector3(maxX, 0f, maxZ),
            new Vector3(maxX, 0f, minZ)
        };
        mesh.normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.uv = new Vector2[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, sizeZ / FloorTextureTileSize),
            new Vector2(sizeX / FloorTextureTileSize, sizeZ / FloorTextureTileSize),
            new Vector2(sizeX / FloorTextureTileSize, 0f)
        };
        // Orden horario visto desde arriba: la cara visible apunta hacia +Y.
        mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();

        GameObject floor = CreateChild("Floor", mesh, material, parent);

        BoxCollider collider = floor.AddComponent<BoxCollider>();
        collider.center = new Vector3((minX + maxX) * 0.5f, -FloorColliderThickness * 0.5f, (minZ + maxZ) * 0.5f);
        collider.size = new Vector3(sizeX, FloorColliderThickness, sizeZ);
    }

    // ---------------------------------------------------------------- Utilidades

    static GameObject CreateChild(string name, Mesh mesh, Material material, Transform parent)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        child.AddComponent<MeshRenderer>().sharedMaterial = material;
        child.isStatic = true;
        return child;
    }

    // Acumula rectangulos (4 vertices con normal propia, como las caras de un cubo).
    class QuadMeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public bool IsEmpty => vertices.Count == 0;

        // a, b, c, d: esquinas en orden consecutivo alrededor del rectangulo.
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int k = 0; k < 4; k++) normals.Add(normal);

            // UV en unidades del mundo para que la textura se repita sin estirarse.
            float u = Vector3.Distance(a, b);
            float v = Vector3.Distance(b, c);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, v));
            uvs.Add(new Vector2(0f, v));

            // Unity muestra la cara cuyos vertices van en sentido horario vista de frente;
            // se elige el orden para que la cara visible apunte hacia "normal".
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f)
            {
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }
            else
            {
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 1);
                triangles.Add(i); triangles.Add(i + 3); triangles.Add(i + 2);
            }
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
