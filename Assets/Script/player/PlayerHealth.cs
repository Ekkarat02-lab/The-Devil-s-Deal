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
        [Tooltip("Seconds the player can't be hurt by enemies again after a hit")]
        public float contactDamageCooldown = 1.0f;
        private float nextContactDamageTime;

        [Header("Health")]
        public int initialHealth = 100;
        public Text healthText;
        public Slider healthSlider;

        private int currentHealth;
        public int CurrentHealth => currentHealth;
        public int MaxHealth => initialHealth;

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
            if (GetComponent<PlayerFocus>() == null) gameObject.AddComponent<PlayerFocus>();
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
            // Vitality upgrades bought and hearts found earlier in the run. No levels: that is all of it.
            initialHealth += Inventory.UpgradeLevel(UpgradeType.MaxHealth) * Inventory.HealthPerUpgrade + Inventory.Hearts * Inventory.HealthPerHeart;
            currentHealth = initialHealth;
            if (healthSlider != null)
            {
                healthSlider.maxValue = initialHealth;
                healthSlider.value = initialHealth;
            }
            UpdateHealthText();
        }

        // Vitality bought in the shop or a heart found mid-level: the new max HP comes filled.
        public void AddMaxHealth(int amount)
        {
            initialHealth += amount;
            if (!deathAnimationPlayed && currentHealth > 0) currentHealth += amount;
            if (healthSlider != null) healthSlider.maxValue = initialHealth;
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
            Script.World.WorldSave.CountDeath();
            Script.World.LostCoins.Drop(gameObject);
            Script.Enemy.EnemyBrain.PlayerDied();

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
            if (other.gameObject.CompareTag("Health") && !deathAnimationPlayed && currentHealth > 0)
            {
                // Always picked up; at full health it is used up without healing (cap at max).
                currentHealth = Mathf.Min(initialHealth, currentHealth + 50);
                Script.ManagerGame.Checkpoint.RecordPickup(other.gameObject);
                Destroy(other.gameObject);
            }
            else if (other.gameObject.CompareTag("Enemy"))
            {
                HitByEnemy(other.transform);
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
                HitByEnemy(other.transform);
            }
        }

        // Enter only fires on first contact, so an enemy pressed against the player dealt damage once.
        // Stay hits again once the player can be hurt again (HitByEnemy checks).
        private void OnCollisionStay2D(Collision2D other)
        {
            if (other.gameObject.CompareTag("Enemy"))
            {
                HitByEnemy(other.transform);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Enemy"))
            {
                HitByEnemy(other.transform);
            }
        }

        private void HitByEnemy(Transform source)
        {
            // During a cutscene the player can't move, so nothing may hurt them either.
            if (Time.time < nextContactDamageTime || currentHealth <= 0 || Script.World.Cutscene.Playing || Script.World.SafeZone.PlayerInside)
            {
                return;
            }

            TakeDamage(Random.Range(minDamageInEnemy, maxDamageInEnemy) * Script.World.EnemyZones.DamageOf(source) * Script.Enemy.EnemyBrain.Skill);
            float safeTime = contactDamageCooldown * Charms.SafeTimeScale;
            nextContactDamageTime = Time.time + safeTime;
            UpdateHealthText();
            Script.player.CameraFollow.Shake(0.2f, 0.2f);
            if (currentHealth <= 0)
            {
                return;
            }

            // Blinks for as long as the player can't be hurt again (one blink = 0.2 s).
            Flash(Mathf.CeilToInt(safeTime / 0.2f));
            if (TryGetComponent(out PlayerMovement movement)) movement.KnockBack(source.position.x);
        }

        // Called by PlayerMovement when a landing is higher than its safe fall height.
        public void TakeFallDamage(float damage)
        {
            if (currentHealth <= 0 || Script.World.SafeZone.PlayerInside)
            {
                return;
            }

            TakeDamage(damage);
            UpdateHealthText();
            Script.player.CameraFollow.Shake(0.25f, 0.3f);

            // No hurt animation clip exists, so "hurt" is a red flash plus blood.
            Flash(hurtFlashCount);

            if (bloodEffect == null)
            {
                bloodEffect = CreateBloodEffect();
            }
            bloodEffect.Play();
        }

        private void Flash(int count)
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (spriteRenderer == null)
            {
                return;
            }

            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(HurtFlash(count));
        }

        private IEnumerator HurtFlash(int count)
        {
            for (int i = 0; i < count; i++)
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

        // Health potion from the inventory, focus, or a kill with the Bloodthirst charm. False (so the potion is kept) at full health or when dead.
        public bool HealFromPotion(int amount)
        {
            if (deathAnimationPlayed || currentHealth <= 0 || currentHealth >= initialHealth || Script.ManagerGame.Difficulty.NoHealing)
            {
                return false;
            }

            currentHealth = Mathf.Min(initialHealth, currentHealth + amount);
            UpdateHealthText();
            HealEffect();
            return true;
        }

        private static readonly Color HealGlow = new Color(0.4f, 1f, 0.55f);
        private Coroutine healRoutine;

        // Every heal shows (potion, focus, Bloodthirst): green motes rise off the body, which glows for a moment.
        private void HealEffect()
        {
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body == null) return;
            Script.Enemy.EnemyFx.Burst(body, (Vector2)body.bounds.center + Vector2.down * 0.8f, HealGlow, 24, 3.5f, 0.9f, -1.2f);
            Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Holy, body.bounds.center, 6.5f, body, transform);
            if (healRoutine != null) StopCoroutine(healRoutine);
            healRoutine = StartCoroutine(HealFade(body));
        }

        private IEnumerator HealFade(SpriteRenderer body)
        {
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                body.color = Color.Lerp(HealGlow, Color.white, t / 0.5f);
                yield return null;
            }
            body.color = Color.white;
        }

        private void TakeDamage(float damage)
        {
            if (currentHealth > 0)
            {
                damage *= Script.ManagerGame.Difficulty.DamageTaken * Script.World.Pacts.DamageTaken;
                if (Script.ManagerGame.Difficulty.OneHit) damage = currentHealth;
                currentHealth = Mathf.Max(0, currentHealth - (int)damage);

                if (currentHealth > 0)
                {
                    UpdateHealthText();
                }
            }
        }
    }
}
