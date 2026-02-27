using UnityEngine;

namespace GoldorTD.Game.Enemy
{
    [CreateAssetMenu(menuName = "GoldorTD/Enemy Stats", fileName = "EnemyStats")]
    public class EnemyStats : ScriptableObject
    {
        [SerializeField] private float maxHealth = 10f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private int baseDamage = 1;
        [SerializeField] private int goldReward = 1;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public int BaseDamage => baseDamage;
        public int GoldReward => goldReward;
    }
}
