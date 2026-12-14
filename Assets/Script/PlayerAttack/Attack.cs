using System.Collections;
using UnityEngine;

namespace Script.PlayerAttack
{
    public class Attack : MonoBehaviour
    {
        // Include the Power Potion boost, so every hit (slash, dash, wave) gets it.
        public float MinDamage => minDamage * DamageBoost;
        public float MaxDamage => maxDamage * DamageBoost;

        private float damageBoost = 1f;
        private float damageBoostUntil;
        private float DamageBoost => Time.time < damageBoostUntil ? damageBoost : 1f;
        public float BoostTimeLeft => Mathf.Max(0f, damageBoostUntil - Time.time);

        public void BoostDamage(float multiplier, float seconds)
        {
            damageBoost = multiplier;
            damageBoostUntil = Time.time + seconds;
        }

        [Header("Attack")]
        [Tooltip("Kept for existing Inspector data. Attacks are now gated by animation completion.")]
        public float fireRate = 0.2f;
        [SerializeField] private float hitDelay = 0.15f;
        [SerializeField] private float animationStateTimeout = 0.5f;
        [SerializeField] private float fallbackAttackDuration = 0.4f;

        [Header("References")]
        public GameObject hitArea;
        public AudioSource swordSound;
        public float minDamage = 0.0f;
        public float maxDamage = 0.0f;

        private const string AttackParameter = "Attack";
        private const string AttackState = "Base Layer.Player_Attack 0";

        private Animator animator;
        private bool isAttacking;
        [SerializeField] private float skillCooldown = 5f;
        [SerializeField] private float skillDamageMultiplier = 2f;
        private float nextSkillTime;

        [Header("Double slash (key 2)")]
        [SerializeField] private float doubleSlashCooldown = 2f;
        private float nextDoubleSlashTime;
        private bool comboRunning;

        [Header("Growing slash (key 3)")]
        [SerializeField] private float growingSlashCooldown = 6f;
        [SerializeField] private float growingSlashSpeed = 8f;
        [SerializeField] private float growingSlashLifetime = 1.2f;
        [Tooltip("Size at the end of its flight, times the normal slash")]
        [SerializeField] private float growingSlashEndScale = 3f;
        [Tooltip("Seconds between hits on the same enemy; each hit multiplies x2, x4, x6, x8")]
        [SerializeField] private float growingSlashTickInterval = 0.25f;
        [SerializeField] private Color growingSlashColor = new Color(1f, 0.35f, 0.35f, 0.6f);
        private float nextGrowingSlashTime;

        private const int ComboSlashCount = 2;

        // For the HUD's skill slots: seconds left on the cooldown, and its full length.
        public (float left, float total) RightClickCooldown => (Mathf.Max(0f, nextSkillTime - Time.time), skillCooldown);
        public (float left, float total) SlashCooldown => (Mathf.Max(0f, nextDoubleSlashTime - Time.time), doubleSlashCooldown);
        public (float left, float total) WaveCooldown => (Mathf.Max(0f, nextGrowingSlashTime - Time.time), growingSlashCooldown);

        private void Awake()
        {
            animator = GetComponent<Animator>();
        }

        private void Update()
        {
            // Paused: clicks on the pause menu buttons must not swing the sword.
            if (comboRunning || Script.ManagerGame.PauseMenu.IsPaused)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha2) && !isAttacking && animator != null && Time.time >= nextDoubleSlashTime)
            {
                nextDoubleSlashTime = Time.time + doubleSlashCooldown;
                StartCoroutine(DoubleSlash());
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3) && !isAttacking && animator != null && Time.time >= nextGrowingSlashTime)
            {
                nextGrowingSlashTime = Time.time + growingSlashCooldown;
                StartCoroutine(AttackRoutine(1f, true));
            }
            else if (Input.GetKeyDown(KeyCode.Mouse0) && !isAttacking && animator != null)
            {
                StartCoroutine(AttackRoutine(1f));
            }
            else if (Input.GetMouseButtonDown(1) && !isAttacking && animator != null &&
                     ExperienceManager.Instance != null && ExperienceManager.Instance.Level >= 2 && Time.time >= nextSkillTime)
            {
                nextSkillTime = Time.time + skillCooldown;
                StartCoroutine(AttackRoutine(skillDamageMultiplier));
            }
        }

        // Skill 1 (dash strike): PlayerMovement calls this when the dash arrives at the enemy.
        public void DashStrike()
        {
            if (!isAttacking && !comboRunning && animator != null)
            {
                StartCoroutine(AttackRoutine(1f));
            }
        }

        // Two normal slashes back to back; comboRunning blocks clicks in the gaps.
        private IEnumerator DoubleSlash()
        {
            comboRunning = true;
            int slashes = ComboSlashCount;
            for (int i = 0; i < slashes; i++)
            {
                yield return StartCoroutine(AttackRoutine(1f));
            }
            comboRunning = false;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            isAttacking = false;
            comboRunning = false;

            if (animator != null)
            {
                animator.SetBool(AttackParameter, false);
            }
        }

        private IEnumerator AttackRoutine(float damageMultiplier, bool growingSlash = false)
        {
            isAttacking = true;
            animator.SetBool(AttackParameter, true);

            if (swordSound != null)
            {
                swordSound.Play();
            }

            StartCoroutine(SpawnHitAreaAfterDelay(damageMultiplier, growingSlash));
            yield return StartCoroutine(WaitForAttackAnimation());

            animator.SetBool(AttackParameter, false);

            // Let the Animator leave the attack state before accepting another click.
            yield return null;
            isAttacking = false;
        }

        private IEnumerator WaitForAttackAnimation()
        {
            float timeoutAt = Time.time + animationStateTimeout;

            while (!IsPlayingAttackAnimation() && Time.time < timeoutAt)
            {
                yield return null;
            }

            if (!IsPlayingAttackAnimation())
            {
                yield return new WaitForSeconds(fallbackAttackDuration);
                yield break;
            }

            while (IsPlayingAttackAnimation() && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                yield return null;
            }
        }

        private IEnumerator SpawnHitAreaAfterDelay(float damageMultiplier, bool growingSlash)
        {
            yield return new WaitForSeconds(hitDelay);

            if (hitArea == null)
            {
                yield break;
            }

            // The prefab's own position is the offset in front of the player; spawning at transform.position
            // dropped it, so the slash started centred on the player and also hit enemies behind them.
            Vector3 spawnPosition = transform.TransformPoint(hitArea.transform.localPosition);
            GameObject hitAreaInstance = Instantiate(hitArea, spawnPosition, transform.rotation);

            if (growingSlash)
            {
                // Same slash, different behaviour: drop the one-hit damage and the short straight flight.
                // Destroy, not disable: trigger callbacks still reach disabled scripts.
                Destroy(hitAreaInstance.GetComponent<TestProjectile>());
                Destroy(hitAreaInstance.GetComponent<SlashBlade>());

                GrowingSlash wave = hitAreaInstance.AddComponent<GrowingSlash>();
                wave.minDamage = MinDamage;
                wave.maxDamage = MaxDamage;
                wave.speed = growingSlashSpeed;
                wave.lifetime = growingSlashLifetime;
                wave.endScale = growingSlashEndScale;
                wave.tickInterval = growingSlashTickInterval;

                SpriteRenderer sprite = hitAreaInstance.GetComponent<SpriteRenderer>();
                if (sprite != null) sprite.color = growingSlashColor;
                yield break;
            }

            TestProjectile projectile = hitAreaInstance.GetComponent<TestProjectile>();

            if (projectile != null)
            {
                projectile.damage = Random.Range(MinDamage, MaxDamage) * damageMultiplier;
            }
        }

        private bool IsPlayingAttackAnimation()
        {
            return animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName(AttackState);
        }

        public void LevelUp()
        {
            minDamage += 10;
            maxDamage += 10;
        }
    }
}
