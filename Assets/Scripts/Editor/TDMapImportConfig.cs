using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "TD/Map Import Config", fileName = "TDMapImportConfig")]
public class TDMapImportConfig : ScriptableObject
{
    [Header("Tiles")]
    public TileBase grassTile;      // G
    public TileBase pathTile;       // P
    public TileBase buildTile;      // B (optional)
    public TileBase obstacleTile;   // X
    public TileBase spawnTile;      // S (optional)
    public TileBase baseTile;       // E (optional)

    [Header("World Objects (optional)")]
    public GameObject spawnPointPrefab; // will be placed at S cell center
    public GameObject basePrefab;       // will be placed at E cell center
}