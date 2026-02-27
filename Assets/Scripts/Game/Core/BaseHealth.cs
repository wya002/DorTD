using UnityEngine;

namespace GoldorTD.Game
{
    public class BaseHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 20;

        private int currentHealth;

        public int CurrentHealth => currentHealth;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            currentHealth -= amount;
            if (currentHealth <= 0)
            {
                currentHealth = 0;
                Debug.Log("Game Over");
            }
        }
    }
}
