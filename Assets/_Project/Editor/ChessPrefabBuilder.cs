using System.IO;
using UnityEditor;
using UnityEngine;

public static class ChessPrefabBuilder
{
    private const string ModelFolder = "Assets/Models";
    private const string MaterialFolder = "Assets/_Project/Materials";
    private const string PieceFolder = "Assets/_Project/Prefabs/Pieces";
    private const string BoardFolder = "Assets/_Project/Prefabs/Board";

    private const int Columns = 8;
    private const int Rows = 16;
    private const float TileHeight = 0.1f;
    private const float FrameWidth = 0.4f;
    private const float FrameHeight = 0.15f;
    private const float MidlineWidth = 0.06f;

    private static readonly (string name, float height)[] Pieces =
    {
        ("Pawn", 0.55f),
        ("Rook", 0.62f),
        ("Knight", 0.7f),
        ("Bishop", 0.75f),
        ("Queen", 0.9f),
        ("King", 1.0f)
    };

    [MenuItem("Gambit Defense/Build Chess Prefabs")]
    public static void BuildAll()
    {
        EnsureFolder(MaterialFolder);
        EnsureFolder(PieceFolder);
        EnsureFolder(BoardFolder);

        Material white = GetOrCreateMaterial("Piece_White", new Color(0.93f, 0.89f, 0.80f), 0.6f);
        Material black = GetOrCreateMaterial("Piece_Black", new Color(0.08f, 0.07f, 0.07f), 0.7f);
        Material lightTile = GetOrCreateMaterial("Board_Light", new Color(0.86f, 0.74f, 0.56f), 0.3f);
        Material darkTile = GetOrCreateMaterial("Board_Dark", new Color(0.47f, 0.31f, 0.18f), 0.3f);
        Material frame = GetOrCreateMaterial("Board_Frame", new Color(0.24f, 0.15f, 0.08f), 0.4f);

        int built = 0;

        foreach (var piece in Pieces)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{piece.name}.fbx");

            if (model == null)
            {
                Debug.LogWarning($"Modell nicht gefunden: {ModelFolder}/{piece.name}.fbx");
                continue;
            }

            if (BuildPiece(model, $"White_{piece.name}", white, piece.height, 0f))
            {
                built++;
            }

            if (BuildPiece(model, $"Black_{piece.name}", black, piece.height, 180f))
            {
                built++;
            }
        }

        BuildBoard(lightTile, darkTile, frame);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Fertig: {built} Figuren-Prefabs und 1 Brett-Prefab erstellt.");
    }

    private static bool BuildPiece(GameObject modelAsset, string prefabName, Material material, float targetHeight, float yRotation)
    {
        GameObject root = new GameObject(prefabName);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.transform.SetParent(root.transform, false);
        model.transform.localRotation = Quaternion.Euler(0f, yRotation, 0f) * model.transform.localRotation;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning($"{prefabName}: Das Modell enthält kein Mesh.");
            Object.DestroyImmediate(root);
            return false;
        }

        Bounds bounds = GetBounds(model);

        if (bounds.size.y > 0f)
        {
            model.transform.localScale *= targetHeight / bounds.size.y;
        }

        bounds = GetBounds(model);
        model.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }

            renderer.sharedMaterials = materials;
        }

        bounds = GetBounds(model);
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = bounds.size;

        SavePrefab(root, $"{PieceFolder}/{prefabName}.prefab");
        return true;
    }

    private static void BuildBoard(Material lightMaterial, Material darkMaterial, Material frameMaterial)
    {
        GameObject root = new GameObject("ChessBoard");
        GameObject tiles = new GameObject("Tiles");
        tiles.transform.SetParent(root.transform, false);

        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"Tile_{(char)('a' + column)}{row + 1}";
                tile.transform.SetParent(tiles.transform, false);
                tile.transform.localPosition = new Vector3(column, -TileHeight * 0.5f, row);
                tile.transform.localScale = new Vector3(1f, TileHeight, 1f);
                tile.GetComponent<MeshRenderer>().sharedMaterial = (column + row) % 2 == 0 ? darkMaterial : lightMaterial;
            }
        }

        GameObject frame = new GameObject("Frame");
        frame.transform.SetParent(root.transform, false);

        float centerX = (Columns - 1) * 0.5f;
        float centerZ = (Rows - 1) * 0.5f;
        float frameY = -TileHeight + FrameHeight * 0.5f;
        float sideLength = Rows + FrameWidth * 2f;

        CreateDecoration(frame.transform, "Frame_Left", new Vector3(-0.5f - FrameWidth * 0.5f, frameY, centerZ), new Vector3(FrameWidth, FrameHeight, sideLength), frameMaterial);
        CreateDecoration(frame.transform, "Frame_Right", new Vector3(Columns - 0.5f + FrameWidth * 0.5f, frameY, centerZ), new Vector3(FrameWidth, FrameHeight, sideLength), frameMaterial);
        CreateDecoration(frame.transform, "Frame_Bottom", new Vector3(centerX, frameY, -0.5f - FrameWidth * 0.5f), new Vector3(Columns, FrameHeight, FrameWidth), frameMaterial);
        CreateDecoration(frame.transform, "Frame_Top", new Vector3(centerX, frameY, Rows - 0.5f + FrameWidth * 0.5f), new Vector3(Columns, FrameHeight, FrameWidth), frameMaterial);

        float midlineZ = Rows * 0.5f - 0.5f;
        CreateDecoration(root.transform, "Midline", new Vector3(centerX, 0.005f, midlineZ), new Vector3(Columns, 0.01f, MidlineWidth), frameMaterial);

        SavePrefab(root, $"{BoardFolder}/ChessBoard.prefab");
    }

    private static void CreateDecoration(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<BoxCollider>());
    }

    private static Bounds GetBounds(GameObject target)
    {
        MeshFilter[] filters = target.GetComponentsInChildren<MeshFilter>();
        Bounds result = new Bounds(target.transform.position, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null)
            {
                continue;
            }

            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 matrix = filter.transform.localToWorldMatrix;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y,
                    (i & 4) == 0 ? local.min.z : local.max.z);

                Vector3 world = matrix.MultiplyPoint3x4(corner);

                if (hasBounds)
                {
                    result.Encapsulate(world);
                }
                else
                {
                    result = new Bounds(world, Vector3.zero);
                    hasBounds = true;
                }
            }
        }

        return result;
    }

    private static Material GetOrCreateMaterial(string name, Color color, float smoothness)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material != null)
        {
            return material;
        }

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
