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

        [Tooltip("Coins the player gets for killing this enemy (not for enemies that fall off the level)")]
        [SerializeField] private int coinAmount = 10;

        [Header("Drop")]
        [Tooltip("Spawned on death by the player, e.g. Prefab/Health_Full. Leave empty for no drop.")]
        [SerializeField] private GameObject dropPrefab;
        [Range(0f, 1f)] [SerializeField] private float dropChance = 0.3f;

        [Header("Knockback")]
        [Tooltip("Speed away from the player when hit; 0 = can't be pushed (bosses)")]
        [SerializeField] private float knockbackSpeed = 7f;
        private const float KnockbackTime = 0.12f;
        private float staggeredUntil;
        // The enemy's own movement waits while this is true, or it would cancel the push in the next physics step.
        public bool IsStaggered => Time.time < staggeredUntil;

        // Its own movement waits too, e.g. while it jumps out of the way of a slash.
        public void Hold(float seconds) => staggeredUntil = Mathf.Max(staggeredUntil, Time.time + seconds);

        // Jumping out of the way: the slash goes through it.
        private float dodgingUntil;
        public bool IsDodging => Time.time < dodgingUntil;

        public void Dodged(float seconds)
        {
            dodgingUntil = Time.time + seconds;
            Hold(seconds);
        }

        private bool isDead;
        private string enemyId;
        public float DamageScale { get; private set; } = 1f;
        private float lift;

        // By EnemyZones, before anything here has run.
        // The balance table of the online database may hold other numbers for this kind (Online): read once,
        // before anything scales them.
        private bool tableRead;

        private void ReadTable()
        {
            if (tableRead) return;
            tableRead = true;
            string kind = Script.ManagerGame.EnemyJournal.KeyOf(name, TryGetComponent(out Script.World.Boss titled) ? titled.Title : null);
            maxhealth = Script.ManagerGame.Online.Number("enemy_" + kind + "_health", maxhealth);
            coinAmount = (int)Script.ManagerGame.Online.Number("enemy_" + kind + "_coins", coinAmount);
        }

        public void Strengthen(float healthScale, float damageScale, float size)
        {
            ReadTable();
            maxhealth = Mathf.Round(maxhealth * healthScale);
            coinAmount = Mathf.RoundToInt(coinAmount * healthScale);
            DamageScale = damageScale;
            if (TryGetComponent(out Collider2D body)) lift = (transform.position.y - body.bounds.min.y) * (size - 1f);
            transform.localScale *= size;
        }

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
                return;
            }

            // Floors are boxes laid end to end at slightly different heights: square corners stopped on every seam.
            Script.player.CharacterController2D.SmoothBoxColliders(GetComponents<BoxCollider2D>(), BodyEdgeRadius);
        }

        private const float BodyEdgeRadius = 0.15f;
        private const float CritDamageMultiplier = 2f;

        private void Start()
        {
            ReadTable();
            if (GetComponent<Script.World.Boss>() == null) maxhealth *= EnemyBrain.Skill;
            maxhealth = Mathf.Round(maxhealth * Script.ManagerGame.Difficulty.EnemyHealth); // bosses too
            health = maxhealth;
            UpdateHealthBar();
            transform.position += Vector3.up * lift; // a larger one's feet back on the floor; not earlier, its id is its position
        }

        // big: shown as a large red number (the wave slash's stacked hits).
        public void DealDamage(float damage, bool big = false)
        {
            if (isDead || damage <= 0f || IsDodging || Script.World.SafeZone.PlayerInside) // a truce both ways
            {
                return;
            }

            // Every player hit (slash, dash, wave) comes through here, so crits and the combo count are rolled once, here.
            damage *= Script.ManagerGame.Charms.DamageScale; // Fury
            bool crit = Random.value < Script.ManagerGame.Inventory.CritChance;
            if (crit) damage *= CritDamageMultiplier;
            Script.ManagerGame.Combo.RegisterHit();
            Script.ManagerGame.DamageNumber.Spawn(TopOfBody(), damage, big, crit);
            Script.player.CameraFollow.HitStop(crit || big ? 0.08f : 0.05f);
            EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), BodyCentre(), EnemyFx.HitSpark, crit || big ? 20 : 10, crit || big ? 9f : 6f, 0.3f);

            if (healthBar != null)
            {
                healthBar.SetActive(true);
            }

            health = Mathf.Max(0f, health - damage);
            UpdateHealthBar();
            EnemyBrain.Alert(transform.position);

            if (health <= 0f)
            {
                Die();
            }
            else
            {
                KnockBack();
            }
        }

        private void KnockBack()
        {
            Script.Player.PlayerHealth player = Script.Player.PlayerHealth.instance;
            if (knockbackSpeed <= 0f || player == null || !TryGetComponent(out Rigidbody2D body))
            {
                return;
            }

            // Never off a ledge: an enemy that falls to its death gives no coins or EXP.
            float direction = Mathf.Sign(transform.position.x - player.transform.position.x);
            if (LedgeCheck.AtLedge(GetComponent<Collider2D>(), direction, LedgeCheck.DefaultGround))
            {
                return;
            }

            body.linearVelocity = new Vector2(direction * knockbackSpeed, body.linearVelocity.y);
            staggeredUntil = Time.time + KnockbackTime;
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
            EnemyBrain.EnemyKilled();
            Script.ManagerGame.EnemyJournal.RecordKill(name, TryGetComponent(out Script.World.Boss titled) ? titled.Title : null);
            // Combo bonus: the hit that killed it already counted.
            float reward = Script.ManagerGame.Combo.RewardMultiplier;
            Script.ManagerGame.Inventory.AddCoins(Mathf.RoundToInt(coinAmount * reward));
            if (Script.ManagerGame.Charms.HealPerKill > 0) Script.Player.PlayerHealth.instance?.HealFromPotion(Script.ManagerGame.Charms.HealPerKill);
            if (GetComponent<AIenemy>() != null && gameObject.name.StartsWith("Devil"))
                ExperienceManager.Instance?.DefeatBoss();
            if (TryGetComponent(out Script.World.Boss boss)) boss.Die(Remove);
            else Remove();
        }

        private void Remove()
        {
            SpriteRenderer look = GetComponentInChildren<SpriteRenderer>();
            EnemyFx.Burst(look, BodyCentre(), EnemyFx.Soul, 35, 5f, 0.9f, -0.4f);
            EnemyFx.Burst(look, BodyCentre(), EnemyFx.HitSpark, 15, 8f, 0.4f);
            float size = look != null ? Mathf.Clamp(look.bounds.size.y * 1.3f, 3f, 9f) : 3f;
            Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Explosion, BodyCentre(), size, look);
            if (GetComponent<Script.World.Boss>() != null)
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Firework, BodyCentre() + Vector2.up * 3f, size * 1.5f, look);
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

        // Above the solid body; trigger colliders (detection ranges) would put the number far off.
        private Vector3 TopOfBody()
        {
            Collider2D part = SolidPart();
            return part != null ? new Vector3(part.bounds.center.x, part.bounds.max.y, 0f) : transform.position;
        }

        private Vector2 BodyCentre()
        {
            Collider2D part = SolidPart();
            return part != null ? part.bounds.center : transform.position;
        }

        private Collider2D SolidPart()
        {
            foreach (Collider2D part in GetComponents<Collider2D>())
            {
                if (part.enabled && !part.isTrigger) return part;
            }
            return null;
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
