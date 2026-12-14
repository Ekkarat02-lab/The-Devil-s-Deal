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
        [Tooltip("Coins the player gets for killing this enemy (not for enemies that fall off the level)")]
        [SerializeField] private int coinAmount = 10;

        [Header("Drop")]
        [Tooltip("Spawned on death by the player, e.g. Prefab/Health_Full. Leave empty for no drop.")]
        [SerializeField] private GameObject dropPrefab;
        [Range(0f, 1f)] [SerializeField] private float dropChance = 0.3f;

        private bool isDead;
        private string enemyId;

        private void Awake()
        {
            // Taken at the start position, before the enemy moves.
            enemyId = Script.ManagerGame.Checkpoint.SceneObjectId(gameObject);

            // Killed before the player died and respawned at a checkpoint: don't come back.
            if (Script.ManagerGame.Checkpoint.WasKilled(enemyId))
            {
                isDead = true;
                gameObject.SetActive(false); // inactive at once, so it never runs, shoots or counts as alive
                Destroy(gameObject);
            }
        }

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
            Script.ManagerGame.Checkpoint.RecordKill(enemyId);
            ExperienceManager.Instance?.AddExperience(expAmount);
            Script.ManagerGame.Inventory.AddCoins(coinAmount);
            if (GetComponent<AIenemy>() != null && gameObject.name.StartsWith("Devil"))
                ExperienceManager.Instance?.DefeatBoss();
            if (dropPrefab != null && Random.value < dropChance)
            {
                Instantiate(dropPrefab, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }

        // Enemies that walk off a ledge landed on the solid DeathZone and lived there forever,
        // so CheckDevil's "all enemies dead" never came true. Removed without XP: the player didn't kill it.
        private void OnCollisionEnter2D(Collision2D other)
        {
            if (!isDead && other.gameObject.CompareTag("DeathZone"))
            {
                isDead = true;
                Script.ManagerGame.Checkpoint.RecordKill(enemyId);
                Destroy(gameObject);
            }
        }

        private void LateUpdate()
        {
            // The world-space bar is a child: when the enemy flips scale.x to face left, the bar mirrors too.
            if (healthBar != null)
            {
                Vector3 scale = healthBar.transform.localScale;
                scale.x = Mathf.Abs(scale.x) * Mathf.Sign(transform.localScale.x);
                healthBar.transform.localScale = scale;
            }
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
