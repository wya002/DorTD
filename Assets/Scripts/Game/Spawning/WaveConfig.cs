using GoldorTD.Game.Enemy;
using UnityEngine;

namespace GoldorTD.Game.Spawning
{
    [CreateAssetMenu(menuName = "GoldorTD/Wave Config", fileName = "WaveConfig")]
    public class WaveConfig : ScriptableObject
    {
        [SerializeField] private EnemyController enemyPrefab;
        [SerializeField] private int count = 5;
        [SerializeField] private float spawnInterval = 1f;

        public EnemyController EnemyPrefab => enemyPrefab;
        public int Count => count;
        public float SpawnInterval => spawnInterval;
    }
}
