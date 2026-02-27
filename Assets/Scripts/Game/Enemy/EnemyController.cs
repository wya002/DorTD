using GoldorTD.Game.Combat;
using GoldorTD.Game.Pathing;
using GoldorTD.Game;
using UnityEngine;

namespace GoldorTD.Game.Enemy
{
    public class EnemyController : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyStats stats;
        [SerializeField] private float reachThreshold = 0.05f;

        private float currentHealth;
        private PathNode currentTargetNode;
        private BaseHealth baseHealth;

        public bool IsAlive => currentHealth > 0f;

        public void Initialize(PathNode startNode, BaseHealth targetBase)
        {
            if (stats == null)
            {
                Debug.LogError($"[Enemy] Missing EnemyStats on {name}. Enemy will be destroyed.");
                Destroy(gameObject);
                return;
            }

            currentTargetNode = startNode;
            baseHealth = targetBase;
            currentHealth = stats.MaxHealth;
        }

        private void Update()
        {
            if (currentTargetNode == null || stats == null || !IsAlive)
            {
                return;
            }

            Vector3 toTarget = currentTargetNode.Position - transform.position;
            float step = stats.MoveSpeed * Time.deltaTime;

            if (toTarget.sqrMagnitude <= reachThreshold * reachThreshold)
            {
                AdvancePath();
                return;
            }

            transform.position += toTarget.normalized * step;
        }

        private void AdvancePath()
        {
            if (currentTargetNode.NextNode == null)
            {
                if (baseHealth != null)
                {
                    baseHealth.TakeDamage(stats.BaseDamage);
                }

                Destroy(gameObject);
                return;
            }

            currentTargetNode = currentTargetNode.NextNode;
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive)
            {
                return;
            }

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                Destroy(gameObject);
            }
        }
    }
}
