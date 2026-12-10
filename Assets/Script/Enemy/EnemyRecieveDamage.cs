using UnityEngine;
using UnityEngine.UI;

namespace Script.Enemy
{
    public class EnemyRecieveDamage : MonoBehaviour
    {
        public float health;
        public float maxhealth;
        public GameObject healthBar;
        public Slider healthBarSlider;

        [SerializeField] private int expAmount = 100;
        private bool isDead;

        private void Start()
        {
            health = maxhealth;
            UpdateHealthBar();
        }

        public void DealDamage(float damage)
        {
            if (isDead || damage <= 0f)
            {
                return;
            }

            if (healthBar != null)
            {
                healthBar.SetActive(true);
            }

            health = Mathf.Max(0f, health - damage);
            UpdateHealthBar();

            if (health <= 0f)
            {
                Die();
            }
        }

        public void HealCharacter(float heal)
        {
            if (isDead || heal <= 0f)
            {
                return;
            }

            health = Mathf.Min(maxhealth, health + heal);
            UpdateHealthBar();
        }

        private void Die()
        {
            isDead = true;
            ExperienceManager.Instance?.AddExperience(expAmount);
            Destroy(gameObject);
        }

        private void UpdateHealthBar()
        {
            if (healthBarSlider != null)
            {
                healthBarSlider.value = maxhealth > 0f ? health / maxhealth : 0f;
            }
        }
    }
}
