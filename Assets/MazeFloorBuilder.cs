using UnityEngine;

// Construye el piso del laberinto como un unico quad (2 triangulos) con un BoxCollider.
//
// Antes se colocaba un Plane de Unity (10x10 unidades, 121 vertices y 200 triangulos)
// en cada celda transitable de 1x1, de modo que cada punto del suelo quedaba cubierto
// por unos 100 planos superpuestos. En Medio y Dificil eso sumaba millones de
// triangulos y un MeshCollider enorme, mas de lo que soportan las Oculus Quest 2.
public static class MazeFloorBuilder
{
    public const string FloorName = "CombinedFloors";

    // El Plane anterior media 10x10, asi que el piso sobresalia 5 unidades mas alla
    // de las celdas del borde. Se conserva ese margen para no dejar huecos.
    public const float DefaultMargin = 5f;

    // Unidades que cubre una repeticion de la textura (igual que el Plane de Unity).
    const float TextureTileSize = 10f;

    // Grosor del BoxCollider, hacia abajo desde y = 0, para evitar que el jugador
    // atraviese el suelo.
    const float ColliderThickness = 1f;

    public static GameObject Build(int rows, int columns, Vector2 cellSize, Material material, float margin = DefaultMargin)
    {
        // Las celdas se ubican en (x * cellSize.x, 0, y * cellSize.y), centradas en ese punto.
        float minX = -margin;
        float minZ = -margin;
        float maxX = (rows - 1) * cellSize.x + margin;
        float maxZ = (columns - 1) * cellSize.y + margin;
        float sizeX = maxX - minX;
        float sizeZ = maxZ - minZ;

        Mesh mesh = new Mesh { name = FloorName };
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
            new Vector2(0f, sizeZ / TextureTileSize),
            new Vector2(sizeX / TextureTileSize, sizeZ / TextureTileSize),
            new Vector2(sizeX / TextureTileSize, 0f)
        };
        // Orden horario visto desde arriba: la cara visible apunta hacia +Y.
        mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();

        GameObject floor = new GameObject(FloorName);
        floor.AddComponent<MeshFilter>().sharedMesh = mesh;
        floor.AddComponent<MeshRenderer>().sharedMaterial = material;

        BoxCollider collider = floor.AddComponent<BoxCollider>();
        collider.center = new Vector3((minX + maxX) * 0.5f, -ColliderThickness * 0.5f, (minZ + maxZ) * 0.5f);
        collider.size = new Vector3(sizeX, ColliderThickness, sizeZ);

        floor.isStatic = true;
        return floor;
    }

    public static void DestroyExisting()
    {
        GameObject floor = GameObject.Find(FloorName);
        if (floor == null) return;

        // Liberar tambien la malla generada para que no se acumule en el editor.
        MeshFilter filter = floor.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null && filter.sharedMesh.name == FloorName)
        {
            Object.DestroyImmediate(filter.sharedMesh);
        }

        Object.DestroyImmediate(floor);
    }
}
