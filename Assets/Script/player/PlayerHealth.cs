using System.Collections;
using Script.ManagerGame;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth instance;

        private Animator animator;

        [Header("Attack For Enemy")]
        public float minDamageInEnemy = 10.0f;
        public float maxDamageInEnemy = 20.0f;
        [Tooltip("Seconds between hits while the player keeps touching an enemy")]
        public float contactDamageCooldown = 1.0f;
        private float nextContactDamageTime;

        [Header("Health")]
        public int initialHealth = 100;
        public Text healthText;
        public Slider healthSlider;

        private int currentHealth;

        [Header("GameOver")]
        public GameOver gameOverManager;
        private static readonly int Death = Animator.StringToHash("Death");

        private bool deathAnimationPlayed = false;

        [Header("Hurt (fall damage)")]
        [SerializeField] private Color hurtFlashColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private int hurtFlashCount = 3;
        [Tooltip("How long blood keeps dripping after the impact burst")]
        [SerializeField] private float bleedDuration = 1.5f;

        private SpriteRenderer spriteRenderer;
        private ParticleSystem bloodEffect;
        private Coroutine flashRoutine;

        private void Awake()
        {
            instance = this;
            // Item keys and the coin/item HUD; added here so no player prefab or scene needs editing.
            if (GetComponent<PlayerItems>() == null) gameObject.AddComponent<PlayerItems>();
            if (GetComponent<PlayerHUD>() == null) gameObject.AddComponent<PlayerHUD>();
        }

        private void Start()
        {
            animator = GetComponent<Animator>();
            // Not linked in the Inspector (Level_3/Level_4 weren't): without it dying showed no menu at all.
            if (gameOverManager == null)
            {
                gameOverManager = FindAnyObjectByType<GameOver>(FindObjectsInactive.Include);
            }
            currentHealth = initialHealth;
            if (healthSlider != null)
            {
                healthSlider.maxValue = initialHealth;
                healthSlider.value = initialHealth;
            }
            UpdateHealthText();
        }

        private void Update()
        {
            if (currentHealth <= 0 && !deathAnimationPlayed)
            {
                currentHealth = 0;
                DestroyPlayer();
                if (gameOverManager != null) gameOverManager.gameOver();
            }
            else
            {
                if (healthSlider != null) healthSlider.value = currentHealth;
            }
        }

        private void DestroyPlayer()
        {
            if (animator != null) animator.SetTrigger("Death");
            deathAnimationPlayed = true;

            // The body stays for the 1 s death animation: without this it could still walk, dash-strike,
            // slash and pick up potions while dead. Disabling also ends a dash; stop its speed too.
            PlayerMovement movement = GetComponent<PlayerMovement>();
            if (movement != null) movement.enabled = false;
            Script.PlayerAttack.Attack attack = GetComponent<Script.PlayerAttack.Attack>();
            if (attack != null) attack.enabled = false;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            StartCoroutine(WaitAndDestroy(1f));
        }

        private IEnumerator WaitAndDestroy(float waitTime)
        {
            yield return new WaitForSeconds(waitTime);
            gameObject.SetActive(false);
        }

        private void UpdateHealthText()
        {
            if (healthText != null) healthText.text = "HEALTH: " + currentHealth;
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            if (other.gameObject.CompareTag("Health") && !deathAnimationPlayed)
            {
                // Always picked up; at full health it is used up without healing (cap at max).
                currentHealth = Mathf.Min(initialHealth, currentHealth + 50);
                Script.ManagerGame.Checkpoint.RecordPickup(other.gameObject);
                Destroy(other.gameObject);
            }
            else if (other.gameObject.CompareTag("Enemy"))
            {
                HitByEnemy();
            }
            else if (other.gameObject.CompareTag("DeathZone"))
            {
                currentHealth = 0;
            }

            UpdateHealthText();
        }

        // Trigger hits (redblade's SlashBlade, Devil's hitBox) never reach OnCollisionEnter2D.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Enemy"))
            {
                HitByEnemy();
            }
        }

        // Enter only fires on first contact, so an enemy pressed against the player dealt damage once.
        // Stay repeats the hit every contactDamageCooldown seconds; Enter (new contact, bullets) always hits.
        private void OnCollisionStay2D(Collision2D other)
        {
            if (other.gameObject.CompareTag("Enemy") && Time.time >= nextContactDamageTime)
            {
                HitByEnemy();
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Enemy") && Time.time >= nextContactDamageTime)
            {
                HitByEnemy();
            }
        }

        private void HitByEnemy()
        {
            TakeDamage(Random.Range(minDamageInEnemy, maxDamageInEnemy));
            nextContactDamageTime = Time.time + contactDamageCooldown;
            UpdateHealthText();
            Script.player.CameraFollow.Shake(0.2f, 0.2f);
        }

        // Called by PlayerMovement when a landing is higher than its safe fall height.
        public void TakeFallDamage(float damage)
        {
            if (currentHealth <= 0)
            {
                return;
            }

            TakeDamage(damage);
            UpdateHealthText();
            Script.player.CameraFollow.Shake(0.25f, 0.3f);

            // No hurt animation clip exists, so "hurt" is a red flash plus blood.
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (spriteRenderer != null)
            {
                if (flashRoutine != null)
                {
                    StopCoroutine(flashRoutine);
                }
                flashRoutine = StartCoroutine(HurtFlash());
            }

            if (bloodEffect == null)
            {
                bloodEffect = CreateBloodEffect();
            }
            bloodEffect.Play();
        }

        private IEnumerator HurtFlash()
        {
            for (int i = 0; i < hurtFlashCount; i++)
            {
                spriteRenderer.color = hurtFlashColor;
                yield return new WaitForSeconds(0.1f);
                spriteRenderer.color = Color.white;
                yield return new WaitForSeconds(0.1f);
            }
            flashRoutine = null;
        }

        // There is no blood asset in the project, so the effect is built here: a red burst on impact,
        // then drops that keep falling for bleedDuration and stay where they fell (world space).
        private ParticleSystem CreateBloodEffect()
        {
            GameObject bloodObject = new GameObject("Blood");
            bloodObject.transform.SetParent(transform, false);
            bloodObject.transform.localPosition = new Vector3(0f, -1f, 0f);

            ParticleSystem blood = bloodObject.AddComponent<ParticleSystem>();
            // A new ParticleSystem starts playing at once, and its duration can't be changed while it plays.
            blood.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = blood.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = bleedDuration;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0f, 0f), new Color(0.85f, 0.05f, 0.05f));
            main.gravityModifier = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = blood.emission;
            emission.rateOverTime = 15f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 25) });

            ParticleSystem.ShapeModule shape = blood.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // cone points +Z by default; turn it to spray upward

            ParticleSystemRenderer bloodRenderer = bloodObject.GetComponent<ParticleSystemRenderer>();
            bloodRenderer.material = new Material(Shader.Find("Sprites/Default"));
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body != null)
            {
                bloodRenderer.sortingLayerID = body.sortingLayerID;
                bloodRenderer.sortingOrder = body.sortingOrder + 1;
            }

            return blood;
        }

        public bool IsDead => deathAnimationPlayed;

        // Health potion from the inventory. False (so the potion is kept) at full health or when dead.
        public bool HealFromPotion(int amount)
        {
            if (deathAnimationPlayed || currentHealth >= initialHealth)
            {
                return false;
            }

            currentHealth = Mathf.Min(initialHealth, currentHealth + amount);
            UpdateHealthText();
            return true;
        }

        private void TakeDamage(float damage)
        {
            if (currentHealth > 0)
            {
                currentHealth = Mathf.Max(0, currentHealth - (int)damage);

                if (currentHealth > 0)
                {
                    UpdateHealthText();
                }
            }
        }

        public void LevelUp()
        {
            initialHealth += 50;
            currentHealth = initialHealth;
            if (healthSlider != null)
            {
                healthSlider.maxValue = initialHealth;
                healthSlider.value = initialHealth;
            }
            UpdateHealthText();
        }
    }
}
