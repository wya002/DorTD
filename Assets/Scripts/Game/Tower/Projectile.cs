using GoldorTD.Game.Combat;
using UnityEngine;

namespace GoldorTD.Game.Tower
{
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 10f;
        [SerializeField] private float damage = 2f;
        [SerializeField] private float hitDistance = 0.1f;
        [SerializeField] private float maxLifetime = 4f;

        private Transform target;
        private float lifeTimer;

        public void Initialize(Transform targetTransform)
        {
            target = targetTransform;
        }

        private void Update()
        {
            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (target == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            float step = speed * Time.deltaTime;
            float hitThreshold = Mathf.Max(hitDistance, step);
            if (toTarget.sqrMagnitude <= hitThreshold * hitThreshold)
            {
                IDamageable damageable = target.GetComponent<IDamageable>();
                damageable?.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            transform.position += toTarget.normalized * step;
        }
    }
}
