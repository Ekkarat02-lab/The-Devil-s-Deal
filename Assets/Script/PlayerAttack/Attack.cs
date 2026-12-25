using System.Collections;
using UnityEngine;

namespace Script.PlayerAttack
{
    public class Attack : MonoBehaviour
    {
        // Include the Power Potion boost and the Strength upgrade, so every hit (slash, dash, wave) gets them.
        public float MinDamage => minDamage * DamageBoost * Script.ManagerGame.Inventory.DamageScale;
        public float MaxDamage => maxDamage * DamageBoost * Script.ManagerGame.Inventory.DamageScale;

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
        public bool IsBusy => isAttacking || comboRunning;
        [SerializeField] private float skillCooldown = 5f;
        [SerializeField] private float skillDamageMultiplier = 2f;
        private float nextSkillTime;

        [Header("Down slash (down + left click in the air)")]
        [Tooltip("Shorter than hitDelay: while falling, the slash has to come out before the player reaches the enemy")]
        [SerializeField] private float downSlashDelay = 0.05f;
        [Tooltip("How far below the player's centre the slash is (the feet are 3.5 below)")]
        [SerializeField] private float downSlashOffset = 3f;
        private Script.Player.PlayerMovement movement;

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

        [Header("Learned moves (Moves, from scrolls)")]
        [Tooltip("Rising Slash: hold down + slash on the ground")]
        [SerializeField] private float risingSlashDamage = 1.5f;
        [Tooltip("How high it leaps, in jumps")]
        [SerializeField] private float risingSlashJump = 0.9f;
        [Tooltip("How far above the player's centre the slash starts")]
        [SerializeField] private float risingSlashOffset = 2.5f;
        [Tooltip("Charged Slash: seconds the slash key is held")]
        [SerializeField] private float chargeTime = 0.8f;
        [SerializeField] private float chargedSlashDamage = 3f;
        [SerializeField] private float chargedSlashScale = 1.8f;
        [Tooltip("Ground Slam: down + heavy slash in the air, on the heavy slash's cooldown")]
        [SerializeField] private float slamSpeed = 45f;
        [SerializeField] private float slamScale = 1.5f;
        private static readonly Color ChargeGlow = new Color(1f, 0.8f, 0.3f);
        private float chargeFrom = -1f;
        private SpriteRenderer look;

        private const int ComboSlashCount = 2;

        // For the HUD's skill slots: seconds left on the cooldown, and its full length.
        public (float left, float total) RightClickCooldown => (Mathf.Max(0f, nextSkillTime - Time.time), skillCooldown * Script.ManagerGame.Inventory.CooldownScale);
        public (float left, float total) SlashCooldown => (Mathf.Max(0f, nextDoubleSlashTime - Time.time), doubleSlashCooldown * Script.ManagerGame.Inventory.CooldownScale);
        public (float left, float total) WaveCooldown => (Mathf.Max(0f, nextGrowingSlashTime - Time.time), growingSlashCooldown * Script.ManagerGame.Inventory.CooldownScale);

        private void Awake()
        {
            animator = GetComponent<Animator>();
            movement = GetComponent<Script.Player.PlayerMovement>();
            look = GetComponent<SpriteRenderer>();
        }

        // Charged Slash: the slash key kept down after a slash; let go once the glow is full.
        private void Charge()
        {
            if (!Script.ManagerGame.Moves.Knows(Script.ManagerGame.MoveType.ChargedSlash)) return;
            if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.Slash)) chargeFrom = Time.time;
            if (chargeFrom < 0f) return;

            float charged = (Time.time - chargeFrom) / chargeTime;
            if (Script.ManagerGame.Keys.Held(Script.ManagerGame.Keys.Act.Slash))
            {
                if (charged > 0.3f && look != null) look.color = Color.Lerp(Color.white, ChargeGlow, charged); // an ordinary click does not flash
                return;
            }

            StopCharge();
            if (charged >= 1f && !isAttacking && animator != null)
            {
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Lightning, transform.position + transform.right * 2f, 5f, GetComponent<SpriteRenderer>());
                StartCoroutine(AttackRoutine(chargedSlashDamage, scale: chargedSlashScale));
            }
        }

        private void StopCharge()
        {
            if (chargeFrom < 0f) return;
            chargeFrom = -1f;
            if (look != null) look.color = Color.white;
        }

        // Ground Slam, when the floor is reached: a heavy slash to each side at once.
        private void SlamStrike()
        {
            if (hitArea == null) return;
            if (swordSound != null) swordSound.Play();
            Script.player.CameraFollow.Shake(0.2f, 0.25f);
            Vector3 front = transform.TransformPoint(hitArea.transform.localPosition);
            Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Lightning, new Vector2(transform.position.x, front.y + 1.5f), 6f, GetComponent<SpriteRenderer>());
            Vector3 back = new Vector3(2f * transform.position.x - front.x, front.y, front.z);
            foreach ((Vector3 at, Quaternion facing) in new[] { (front, transform.rotation), (back, transform.rotation * Quaternion.Euler(0f, 180f, 0f)) })
            {
                GameObject slash = Instantiate(hitArea, at, facing);
                slash.transform.localScale *= Script.ManagerGame.Charms.SlashScale * slamScale;
                if (slash.TryGetComponent(out TestProjectile projectile)) projectile.damage = Random.Range(MinDamage, MaxDamage) * skillDamageMultiplier;
            }
        }

        private void Update()
        {
            // Paused: clicks on the pause menu buttons must not swing the sword.
            if (comboRunning || Script.ManagerGame.PauseMenu.IsPaused || movement != null && movement.Rooted)
            {
                StopCharge();
                return;
            }

            Charge();

            if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.DoubleSlash) && !isAttacking && animator != null && Time.time >= nextDoubleSlashTime)
            {
                nextDoubleSlashTime = Time.time + SlashCooldown.total;
                StartCoroutine(DoubleSlash());
            }
            else if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.Wave) && !isAttacking && animator != null && Time.time >= nextGrowingSlashTime)
            {
                nextGrowingSlashTime = Time.time + WaveCooldown.total;
                StartCoroutine(AttackRoutine(1f, true));
            }
            else if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.Slash) && !isAttacking && animator != null)
            {
                bool down = movement != null && Script.ManagerGame.Keys.Held(Script.ManagerGame.Keys.Act.Down);
                if (down && !movement.IsAirborne && Script.ManagerGame.Moves.Knows(Script.ManagerGame.MoveType.RisingSlash) && movement.Rise(risingSlashJump))
                    StartCoroutine(AttackRoutine(risingSlashDamage, aim: 1));
                else StartCoroutine(AttackRoutine(1f, aim: down && movement.IsAirborne ? -1 : 0));
            }
            else if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.HeavySlash) && !isAttacking && animator != null && Time.time >= nextSkillTime)
            {
                nextSkillTime = Time.time + RightClickCooldown.total;
                bool slam = movement != null && movement.IsAirborne && Script.ManagerGame.Keys.Held(Script.ManagerGame.Keys.Act.Down)
                    && Script.ManagerGame.Moves.Knows(Script.ManagerGame.MoveType.GroundSlam) && movement.Slam(slamSpeed, SlamStrike);
                if (!slam) StartCoroutine(AttackRoutine(skillDamageMultiplier));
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

        // aim: 0 ahead, -1 down (the down slash), 1 up (Rising Slash).
        private IEnumerator AttackRoutine(float damageMultiplier, bool growingSlash = false, int aim = 0, float scale = 1f)
        {
            isAttacking = true;
            animator.SetBool(AttackParameter, true);
            // The Animator only enters the attack from the ground: in the air no swing showed, and waiting for it
            // blocked the next attack for 0.9 s. Play it directly.
            if (movement != null && movement.IsAirborne) animator.Play(AttackState, 0, 0f);

            if (swordSound != null)
            {
                swordSound.Play();
            }

            StartCoroutine(SpawnHitAreaAfterDelay(damageMultiplier, growingSlash, aim, scale));
            if (!growingSlash && aim == 0) Script.Enemy.EnemyBrain.Swing(transform.position, Mathf.Sign(transform.right.x));
            Script.World.BreakableWall.Struck(transform.position, Mathf.Sign(transform.right.x));
            Script.World.PuzzleSwitch.Struck(transform.position, Mathf.Sign(transform.right.x));
            yield return StartCoroutine(WaitForAttackAnimation());

            animator.SetBool(AttackParameter, false);
            // The attack state has no exit in the air either.
            if (movement != null && movement.IsAirborne) animator.Play(Script.Player.PlayerMovement.JumpState, 0, 0f);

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

        private IEnumerator SpawnHitAreaAfterDelay(float damageMultiplier, bool growingSlash, int aim, float scale)
        {
            yield return new WaitForSeconds(aim != 0 ? downSlashDelay : hitDelay);

            if (hitArea == null)
            {
                yield break;
            }

            // The prefab's own position is the offset in front of the player; spawning at transform.position
            // dropped it, so the slash started centred on the player and also hit enemies behind them.
            Vector3 spawnPosition = transform.TransformPoint(hitArea.transform.localPosition);
            Quaternion spawnRotation = transform.rotation;
            if (aim != 0)
            {
                spawnPosition = transform.position + Vector3.up * (aim < 0 ? -downSlashOffset : risingSlashOffset);
                spawnRotation = Quaternion.Euler(0f, 0f, 90f * aim);
            }
            GameObject hitAreaInstance = Instantiate(hitArea, spawnPosition, spawnRotation);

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

            hitAreaInstance.transform.localScale *= Script.ManagerGame.Charms.SlashScale * scale;
            TestProjectile projectile = hitAreaInstance.GetComponent<TestProjectile>();

            if (projectile != null)
            {
                projectile.damage = Random.Range(MinDamage, MaxDamage) * damageMultiplier;
                if (aim < 0) projectile.OnHit = movement.Bounce;
            }

            // Falls along with the player instead of flying ahead, so the bounce happens at the enemy, not far above it.
            // Upward it must stay ahead of the leaping player.
            if (aim != 0 && hitAreaInstance.TryGetComponent(out SlashBlade blade)) blade.speed = aim < 0 ? movement.FallSpeed : blade.speed + movement.RiseSpeed;
        }

        private bool IsPlayingAttackAnimation()
        {
            return animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName(AttackState);
        }

    }
}
