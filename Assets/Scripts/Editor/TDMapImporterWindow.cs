using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TDMapImporterWindow : EditorWindow
{
    [SerializeField] private TextAsset csvAsset;
    [SerializeField] private TDMapImportConfig config;

    [Header("Target Tilemaps")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap pathTilemap;
    [SerializeField] private Tilemap buildTilemap;
    [SerializeField] private Tilemap blockTilemap;

    [Header("Options")]
    [SerializeField] private bool clearBeforeImport = true;
    [SerializeField] private Vector3Int originCell = Vector3Int.zero; // where (0,0) maps to
    [SerializeField] private bool yDownInCsv = true; // typical CSV exported top->bottom

    [MenuItem("Tools/TD/CSV Map Importer")]
    public static void Open() => GetWindow<TDMapImporterWindow>("TD CSV Map Importer");

    private void OnGUI()
    {
        EditorGUILayout.Space(8);

        csvAsset = (TextAsset)EditorGUILayout.ObjectField("CSV TextAsset", csvAsset, typeof(TextAsset), false);
        config = (TDMapImportConfig)EditorGUILayout.ObjectField("Import Config", config, typeof(TDMapImportConfig), false);

        EditorGUILayout.Space(8);
        grid = (Grid)EditorGUILayout.ObjectField("Grid", grid, typeof(Grid), true);
        groundTilemap = (Tilemap)EditorGUILayout.ObjectField("Ground Tilemap", groundTilemap, typeof(Tilemap), true);
        pathTilemap = (Tilemap)EditorGUILayout.ObjectField("Path Tilemap", pathTilemap, typeof(Tilemap), true);
        buildTilemap = (Tilemap)EditorGUILayout.ObjectField("Build Tilemap (optional)", buildTilemap, typeof(Tilemap), true);
        blockTilemap = (Tilemap)EditorGUILayout.ObjectField("Block Tilemap", blockTilemap, typeof(Tilemap), true);

        EditorGUILayout.Space(8);
        clearBeforeImport = EditorGUILayout.Toggle("Clear Before Import", clearBeforeImport);
        originCell = EditorGUILayout.Vector3IntField("Origin Cell", originCell);
        yDownInCsv = EditorGUILayout.Toggle("CSV Y Down (top->bottom)", yDownInCsv);

        EditorGUILayout.Space(12);

        using (new EditorGUI.DisabledScope(csvAsset == null || config == null || grid == null || groundTilemap == null || pathTilemap == null || blockTilemap == null))
        {
            if (GUILayout.Button("IMPORT CSV → TILEMAPS", GUILayout.Height(34)))
            {
                try
                {
                    Import(csvAsset.text);
                    Debug.Log("✅ TD Map Import complete.");
                }
                catch (Exception e)
                {
                    Debug.LogError($"❌ Import failed: {e}");
                }
            }
        }

        EditorGUILayout.HelpBox(
            "CSV 문자는 G,P,B,X,S,E 를 사용합니다.\n" +
            "G=Grass, P=Path, B=Buildable, X=Obstacle, S=Spawn, E=Base\n" +
            "S/E 타일이 없으면 Path 타일로 대체됩니다.",
            MessageType.Info
        );
    }

    private void Import(string csvText)
    {
        if (clearBeforeImport)
        {
            Undo.RegisterCompleteObjectUndo(groundTilemap, "Clear Ground");
            Undo.RegisterCompleteObjectUndo(pathTilemap, "Clear Path");
            Undo.RegisterCompleteObjectUndo(blockTilemap, "Clear Block");
            if (buildTilemap != null) Undo.RegisterCompleteObjectUndo(buildTilemap, "Clear Build");

            groundTilemap.ClearAllTiles();
            pathTilemap.ClearAllTiles();
            blockTilemap.ClearAllTiles();
            if (buildTilemap != null) buildTilemap.ClearAllTiles();
        }

        // Optional: remove old spawned objects named by importer
        RemoveOldSpawnedObjects("TD_SpawnPoint");
        RemoveOldSpawnedObjects("TD_Base");

        string[] lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        int height = lines.Length;

        Vector3? spawnWorld = null;
        Vector3? baseWorld = null;

        for (int row = 0; row < height; row++)
        {
            string[] cells = lines[row].Split(',');
            int width = cells.Length;

            for (int col = 0; col < width; col++)
            {
                string token = cells[col].Trim();
                if (string.IsNullOrEmpty(token)) continue;

                char c = token[0];

                int y = yDownInCsv ? (height - 1 - row) : row; // flip if CSV starts top row
                Vector3Int cellPos = originCell + new Vector3Int(col, y, 0);

                switch (c)
                {
                    case 'G':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        break;

                    case 'P':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        SetTile(pathTilemap, cellPos, config.pathTile);
                        break;

                    case 'B':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        if (buildTilemap != null && config.buildTile != null)
                            SetTile(buildTilemap, cellPos, config.buildTile);
                        break;

                    case 'X':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        SetTile(blockTilemap, cellPos, config.obstacleTile);
                        break;

                    case 'S':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        SetTile(pathTilemap, cellPos, config.spawnTile != null ? config.spawnTile : config.pathTile);
                        spawnWorld = grid.GetCellCenterWorld(cellPos);
                        break;

                    case 'E':
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        SetTile(pathTilemap, cellPos, config.baseTile != null ? config.baseTile : config.pathTile);
                        baseWorld = grid.GetCellCenterWorld(cellPos);
                        break;

                    default:
                        // Unknown token -> treat as grass
                        SetTile(groundTilemap, cellPos, config.grassTile);
                        break;
                }
            }
        }

        // Place world objects (optional)
        if (spawnWorld.HasValue)
        {
            PlaceWorldObject("TD_SpawnPoint", config.spawnPointPrefab, spawnWorld.Value);
        }

        if (baseWorld.HasValue)
        {
            PlaceWorldObject("TD_Base", config.basePrefab, baseWorld.Value);
        }

        // Refresh
        groundTilemap.RefreshAllTiles();
        pathTilemap.RefreshAllTiles();
        blockTilemap.RefreshAllTiles();
        if (buildTilemap != null) buildTilemap.RefreshAllTiles();

        EditorUtility.SetDirty(groundTilemap);
        EditorUtility.SetDirty(pathTilemap);
        EditorUtility.SetDirty(blockTilemap);
        if (buildTilemap != null) EditorUtility.SetDirty(buildTilemap);
    }

    private void SetTile(Tilemap tm, Vector3Int pos, TileBase tile)
    {
        if (tm == null || tile == null) return;
        Undo.RegisterCompleteObjectUndo(tm, "Set Tile");
        tm.SetTile(pos, tile);
    }

    private void PlaceWorldObject(string name, GameObject prefab, Vector3 position)
    {
        GameObject go;
        if (prefab != null)
        {
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = position;
            go.name = name;
        }
        else
        {
            // fallback empty object
            go = new GameObject(name);
            go.transform.position = position;
        }

        Undo.RegisterCreatedObjectUndo(go, "Create Map Object");
    }

    private void RemoveOldSpawnedObjects(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }
    }
}