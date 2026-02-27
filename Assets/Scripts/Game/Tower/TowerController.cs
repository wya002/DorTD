using GoldorTD.Game.Enemy;
using UnityEngine;

namespace GoldorTD.Game.Tower
{
    public class TowerController : MonoBehaviour
    {
        [SerializeField] private float attackRange = 3f;
        [SerializeField] private float fireRate = 1f;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private LayerMask enemyLayer;

        private float cooldown;
        private readonly Collider2D[] hitBuffer = new Collider2D[32];

        private void Update()
        {
            if (fireRate <= 0f)
            {
                return;
            }

            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
            {
                return;
            }

            EnemyController target = FindTarget2D();
            if (target == null)
            {
                return;
            }

            Fire(target);
            cooldown = 1f / fireRate;
        }

        private EnemyController FindTarget2D()
        {
            int hitCount = Physics2D.OverlapCircleNonAlloc(
                (Vector2)transform.position,
                attackRange,
                hitBuffer,
                enemyLayer
            );

            EnemyController best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = hitBuffer[i];
                if (col == null)
                {
                    continue;
                }

                EnemyController enemy = col.GetComponentInParent<EnemyController>();
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                float dist = (enemy.transform.position - transform.position).sqrMagnitude;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = enemy;
                }

                hitBuffer[i] = null;
            }

            return best;
        }

        private void Fire(EnemyController target)
        {
            if (projectilePrefab == null || firePoint == null)
            {
                return;
            }

            Projectile projectile = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            projectile.Initialize(target.transform);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
