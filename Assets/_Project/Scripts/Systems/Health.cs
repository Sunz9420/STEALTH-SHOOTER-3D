using System;
using UnityEngine;

namespace StealthShooter.Systems
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Vector3 noiseOrigin, float noiseRadius);
    }

    public class Health : MonoBehaviour, IDamageable
    {
        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField] private float destroyDelay = 0.1f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        // Nhận sát thương từ RaycastGun và chuyển tiếp vào logic trừ máu hiện có
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Vector3 noiseOrigin, float noiseRadius)
        {
            TakeDamage(amount);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            Debug.Log($"{gameObject.name} nhận {amount} sát thương | Máu còn: {CurrentHealth}/{maxHealth}");

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;

            Debug.Log($"{gameObject.name} đã bị hạ gục!");
            OnDied?.Invoke();

            if (destroyOnDeath)
            {
                Destroy(gameObject, destroyDelay);
            }
        }
    }
}