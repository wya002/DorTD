using System.Collections;
using GoldorTD.Game.Enemy;
using GoldorTD.Game.Pathing;
using GoldorTD.Game;
using UnityEngine;

namespace GoldorTD.Game.Spawning
{
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private WaveConfig[] waves;
        [SerializeField] private PathNode pathStartNode;
        [SerializeField] private BaseHealth baseHealth;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float delayBetweenWaves = 4f;
        [SerializeField] private bool autoStart = true;

        private bool started;

        private void Start()
        {
            if (autoStart)
            {
                StartSpawning();
            }
        }

        public void StartSpawning()
        {
            if (started)
            {
                return;
            }

            started = true;
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            foreach (WaveConfig wave in waves)
            {
                if (wave == null || wave.EnemyPrefab == null)
                {
                    continue;
                }

                for (int i = 0; i < wave.Count; i++)
                {
                    SpawnEnemy(wave.EnemyPrefab);
                    yield return new WaitForSeconds(wave.SpawnInterval);
                }

                yield return new WaitForSeconds(delayBetweenWaves);
            }
        }

        private void SpawnEnemy(EnemyController prefab)
        {
            Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : transform.position;
            EnemyController enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
            enemy.Initialize(pathStartNode, baseHealth);
        }
    }
}
