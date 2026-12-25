using Script.ManagerGame;
using Script.player;
using UnityEngine;

namespace Script.Player
{
    public class PlayerMovement : MonoBehaviour
    {
        [Header("References")]
        public CharacterController2D controller;
        public Animator animator;
        [SerializeField] private Animator smokeAnimator;

        [Header("Movement")]
        public float runSpeed = 15f;
        [SerializeField] private float inputDeadZone = 0.1f;

        [Tooltip("A fall (no jump) must last this long to puff smoke on landing; filters tiny bumps on tile seams/slopes")]
        [SerializeField] private float minFallTimeForSmoke = 0.2f;

        [Tooltip("Jump buffer: a jump pressed this many seconds before landing still happens on touchdown")]
        [SerializeField] private float jumpBufferTime = 0.15f;

        [Header("Fall damage")]
        [Tooltip("Drops up to this height (from the ground you left to the ground you land on) are free. " +
                 "Measured ground-to-ground, so a normal or double jump onto the same level never hurts.")]
        [SerializeField] private float safeFallHeight = 10f;
        [SerializeField] private float fallDamagePerUnit = 5f;
        [Tooltip("Seconds without control after a hurting fall")]
        [SerializeField] private float hurtStunTime = 0.4f;

        [Header("Down slash bounce and knockback")]
        [Tooltip("Upward speed after a down slash hits an enemy, times a normal jump")]
        [SerializeField] private float bounceJumpFactor = 0.85f;
        [Tooltip("Speed away from an enemy that hurt the player, and upwards")]
        [SerializeField] private Vector2 hurtKnockback = new Vector2(10f, 8f);
        [SerializeField] private float hurtKnockbackTime = 0.2f;
        private float knockbackUntil;

        [Header("Dash strike (key 1)")]
        [Tooltip("Looks this far left and right for the nearest enemy to dash at")]
        [SerializeField] private float upgradedStrikeRange = 9f; // the old level 3 range: no levels now, so from the start
        [Tooltip("Enemies higher or lower than this (centre to centre) are ignored: no dashing at a ledge above")]
        [SerializeField] private float strikeHeightTolerance = 3f;
        [SerializeField] private float strikeDashSpeed = 25f;
        [Tooltip("Stop this far short of the enemy's body, then slash")]
        [SerializeField] private float strikeGap = 0.3f;
        [Tooltip("Enemies the dash runs into take a normal hit times this (once per dash), before the slash")]
        [SerializeField] private float dashHitDamageMultiplier = 1f;
        [Tooltip("With no enemy in range: dash this far forward and slash anyway")]

        [SerializeField] private float dashSpeed = 24f; // 6 m / 24 = 0.25 s: quick, and long enough to read as a dash
        [SerializeField] private float dashCooldown = 0.5f;
        [SerializeField] private float upgradedDashDistance = 6f; // with no enemy in range (2 m felt like a stumble)
        [Tooltip("Run animation speed while dashing. The run cycle is 0.68 s and a dash only 0.1 s, so at normal speed\n" +
                 "the dash shows just the first run frame and looks like no animation at all.")]
        [SerializeField] private float dashAnimationSpeed = 6f;

        [Header("Air dash (key K)")]
        [SerializeField] private float airDashSpeed = 32f; // running is 15, the dash strike 24
        [SerializeField] private float airDashDistance = 8f;

        private const string GroundedParameter = "Grounded";
        private const string SpeedParameter = "Speed";
        private const string JumpParameter = "jump";
        private const string SmokeState = "Base Layer.smoke";
        public const string JumpState = "Base Layer.player_jump_part1";
        private const string RunState = "Base Layer.Player_Run";

        private float horizontalInput;
        private bool jumpAnimationRequested;
        private bool jumpedSinceLastLanding;
        private float lastGroundedTime;
        private float lastGroundY;
        private readonly RaycastHit2D[] groundBelow = new RaycastHit2D[1];
        private float stunnedUntil;
        private PlayerHealth health;
        private bool jumpQueued;
        private float jumpBufferedUntil;
        private Vector3 smokeOffset;

        private Rigidbody2D body;
        private bool dashQueued;
        private bool dashing;
        public bool IsDashing => dashing;
        public bool DashUnlocked { get; set; } = true; // WorldPickup takes it away until found
        private float dashDirection;
        private float dashStartX;
        private float activeDashDistance;
        private float activeDashSpeed;
        private readonly System.Collections.Generic.HashSet<Script.Enemy.EnemyRecieveDamage> dashHits =
            new System.Collections.Generic.HashSet<Script.Enemy.EnemyRecieveDamage>();
        private Script.PlayerAttack.Attack attack;
        private float dashEndTime;
        private bool airDashReady = true; // once each time in the air
        private bool airDashQueued;
        private float airDashUntil;
        private float airDashDirection;
        private float nextDashTime;
        public (float left, float total) StrikeCooldown => (Mathf.Max(0f, nextDashTime - Time.time), dashCooldown * Inventory.CooldownScale);

        private void Awake()
        {
            if (!Checkpoint.MoveToSaved(transform)) Script.World.PlayerStart.Place(transform);

            if (controller == null)
            {
                controller = GetComponent<CharacterController2D>();
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            body = GetComponent<Rigidbody2D>();
            // Time.time keeps counting across scene reloads; without this every respawn puffed smoke on frame 1.
            lastGroundedTime = Time.time;
            lastGroundY = transform.position.y;
            health = GetComponent<PlayerHealth>();
            attack = GetComponent<Script.PlayerAttack.Attack>();

            if (smokeAnimator == null)
            {
                Transform smokeTransform = transform.Find("Smoke");
                smokeAnimator = smokeTransform != null ? smokeTransform.GetComponent<Animator>() : null;
            }

            if (smokeAnimator != null)
            {
                // As a child the puff ran/jumped along with the player; detached it stays where we landed.
                smokeOffset = smokeAnimator.transform.position - transform.position;
                smokeAnimator.transform.SetParent(null, true);
            }
        }

        private void OnDestroy()
        {
            if (smokeAnimator != null)
            {
                Destroy(smokeAnimator.gameObject);
            }
        }

        private void OnEnable()
        {
            if (controller == null)
            {
                return;
            }

            controller.Jumped += HandleJumped;
            controller.Landed += HandleLanded;
        }

        private void OnDisable()
        {
            if (controller == null)
            {
                return;
            }

            // Disabled mid-dash (death, scene change): don't leave the next animation running fast.
            if (animator != null) animator.speed = 1f;
            controller.Jumped -= HandleJumped;
            controller.Landed -= HandleLanded;
            controller.SetWalkingSound(false);
        }

        private void Update()
        {
            if (PauseMenu.IsPaused)
            {
                controller.SetWalkingSound(false); // audio ignores timeScale: footsteps ran on under the menu
                return;
            }

            // Hurt by a fall: no walking, jumping or dashing for a moment.
            bool stunned = Time.time < stunnedUntil || Rooted;
            horizontalInput = stunned ? 0f : Script.ManagerGame.Keys.Horizontal;

            if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.Jump) && !stunned)
            {
                jumpQueued = true;
            }

            if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.Dash) && DashUnlocked && !stunned && !dashing && Time.time >= nextDashTime)
            {
                dashQueued = true;
            }

            if (Script.ManagerGame.Keys.Down(Script.ManagerGame.Keys.Act.AirDash)) TryAirDash();

            UpdateAnimator();
            if (!dashing)
            {
                UpdateFacingDirection();
            }
        }

        // A fast straight dash the way the player faces, only in the air and once until they land or hold a wall.
        // It moves only: no hit, and it does not break dash walls.
        public bool TryAirDash()
        {
            // Not out of a Ground Slam: it would float away and still strike on landing.
            if (!airDashReady || dashing || slamLanded != null || controller.IsGrounded() || Rooted || Time.time < stunnedUntil || Time.time < knockbackUntil) return false;
            airDashReady = false;
            airDashQueued = true;
            return true;
        }

        private void FixedUpdate()
        {
            // Landed fires inside UpdateGroundedState, so HandleLanded still sees the time before this landing.
            controller.UpdateGroundedState();
            if (controller.IsGrounded())
            {
                lastGroundedTime = Time.time;
                lastGroundY = body.position.y;
                airDashReady = true;
            }
            else if (controller.WallSliding)
            {
                airDashReady = true;
                lastGroundY = body.position.y; // a fall is measured from where the player let go of the wall
            }
            else if (health != null && lastGroundY - body.position.y > safeFallHeight && NothingBelow())
            {
                // Bottomless pits (Level_3, Level_5) have no DeathZone: the player fell forever.
                health.TakeFallDamage(health.CurrentHealth);
            }

            // Knocked back: the throw runs its course before the player has control again.
            if (Time.time < knockbackUntil)
            {
                dashQueued = false;
                airDashQueued = false;
                airDashUntil = 0f;
                return;
            }

            if (airDashQueued)
            {
                airDashQueued = false;
                airDashDirection = Mathf.Sign(transform.right.x);
                airDashUntil = Time.time + airDashDistance / airDashSpeed;
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Wind, body.position, 5f, GetComponent<SpriteRenderer>()).flipX = airDashDirection < 0f;
            }
            if (Time.time < airDashUntil)
            {
                // Straight line, like the dash strike: y = 0 cancels gravity for its quarter second.
                body.linearVelocity = new Vector2(airDashDirection * airDashSpeed, 0f);
                return;
            }

            if (dashQueued)
            {
                dashQueued = false;
                dashing = true;
                dashStartX = body.position.x;
                dashHits.Clear();

                Bounds target = default;
                if (FindStrikeTarget(upgradedStrikeRange, ref target))
                {
                    // Turn to the enemy (it may be behind) and stop just short of its body.
                    Bounds self = SolidBounds(gameObject);
                    dashDirection = Mathf.Sign(target.center.x - self.center.x);
                    transform.eulerAngles = dashDirection > 0f ? Vector3.zero : new Vector3(0f, 180f, 0f);
                    float gap = dashDirection > 0f ? target.min.x - self.max.x : self.min.x - target.max.x;
                    activeDashDistance = Mathf.Max(0f, gap - strikeGap);
                    activeDashSpeed = strikeDashSpeed;
                }
                else
                {
                    // Facing comes from the Y rotation set in UpdateFacingDirection (180° = left).
                    dashDirection = Mathf.Sign(transform.right.x);
                    activeDashDistance = upgradedDashDistance;
                    activeDashSpeed = dashSpeed;
                }

                // Time cap so a wall in the way can't keep the dash going forever.
                dashEndTime = Time.time + 2f * activeDashDistance / activeDashSpeed;
                nextDashTime = Time.time + StrikeCooldown.total;

                // Play directly: Idle -> Run needs Grounded, so a mid-air dash would never reach it otherwise.
                if (animator != null)
                {
                    animator.Play(RunState, 0, 0f);
                    animator.speed = dashAnimationSpeed;
                }
            }

            if (dashing)
            {
                DamageEnemiesHitByDash();

                if (Mathf.Abs(body.position.x - dashStartX) < activeDashDistance && Time.time < dashEndTime)
                {
                    // Straight line: y = 0 cancels gravity, and normal movement is skipped while dashing.
                    body.linearVelocity = new Vector2(dashDirection * activeDashSpeed, 0f);
                    return;
                }

                dashing = false;
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                if (animator != null) animator.speed = 1f;

                // Run has no exit for "in the air", so hand an air dash back to the jump pose.
                if (animator != null && !controller.IsGrounded())
                {
                    animator.Play(JumpState, 0, 0f);
                }

                // Arrived: slash.
                if (attack != null)
                {
                    attack.DashStrike();
                }
            }

            controller.Move(horizontalInput * runSpeed, false);
            if (jumpQueued)
            {
                jumpQueued = false;
                // Jump buffer: pressed just before landing with no jumps left? Keep it and fire on touchdown.
                if (!controller.TryJump())
                {
                    jumpBufferedUntil = Time.time + jumpBufferTime;
                }
            }
            else if (Time.time < jumpBufferedUntil && controller.IsGrounded())
            {
                jumpBufferedUntil = 0f;
                controller.TryJump();
            }

            // After the jump, not on key-up: a tap shorter than one physics step must also give the short hop.
            if (!Script.ManagerGame.Keys.Held(Script.ManagerGame.Keys.Act.Jump)) controller.CutJump();
        }

        public bool Rooted { get; set; } // by PlayerFocus, while it heals
        public bool CanFocus => controller.IsGrounded() && !dashing && Time.time >= stunnedUntil && Time.time >= knockbackUntil;
        public bool IsAirborne => !controller.IsGrounded();

        // After being put somewhere else: a fall is not measured from where the player stood before
        // (Boss Fight mode's Guardian stands 15 under the scene's start: every fight began 23 HP down).
        public void ForgetFall() => lastGroundY = transform.position.y;
        public float FallSpeed => Mathf.Max(0f, -body.linearVelocity.y);
        public float RiseSpeed => Mathf.Max(0f, body.linearVelocity.y);

        // Attack's Rising Slash: off the floor like a jump, this much of one. False when it can't be done now.
        public bool Rise(float jumps)
        {
            if (!enabled || dashing) return false;
            controller.Launch(new Vector2(body.linearVelocity.x, controller.JumpSpeed * jumps), true);
            return true;
        }

        // Attack's Ground Slam: straight down; `landed` is called when the floor is reached.
        private System.Action slamLanded;
        public bool Slam(float speed, System.Action landed)
        {
            if (!enabled || dashing || Time.time < airDashUntil) return false; // the air dash would hold it level
            controller.Launch(new Vector2(0f, -speed), false);
            slamLanded = landed;
            return true;
        }

        // The down slash hit an enemy: spring off it, with the double jump back.
        public void Bounce()
        {
            if (!enabled || dashing) return;
            slamLanded = null; // bounced off a head instead of reaching the floor
            airDashUntil = 0f; // an air dash still running would cancel the bounce
            airDashReady = true;
            controller.Launch(new Vector2(body.linearVelocity.x, controller.JumpSpeed * bounceJumpFactor * Charms.BounceScale), true);
            lastGroundY = body.position.y; // fall damage counts from here, like from any other ground
        }

        // Hurt by an enemy on that side. Not during a dash strike: it would be thrown off before its slash.
        public void KnockBack(float sourceX)
        {
            if (!enabled || dashing) return;
            float away = Mathf.Sign(body.position.x - sourceX);
            // Not back through a doorway into the room just left: the view flipped between the two rooms.
            if (Script.World.CameraRoom.DoorAhead(body.position, away)) away = 0f;
            controller.Launch(new Vector2(away * hurtKnockback.x, hurtKnockback.y), false);
            knockbackUntil = Time.time + hurtKnockbackTime;
        }

        private bool NothingBelow()
        {
            ContactFilter2D ground = new ContactFilter2D { useTriggers = false };
            ground.SetLayerMask(LedgeCheck.DefaultGround);
            return Physics2D.Raycast(body.position, Vector2.down, ground, groundBelow) == 0;
        }

        private void HandleJumped(bool fromAir)
        {
            jumpedSinceLastLanding = true;
            jumpAnimationRequested = true;

            // Double jump or coyote jump: the Animator only enters the jump pose from the ground, so play it here.
            if (fromAir && animator != null)
            {
                animator.Play(JumpState, 0, 0f);
            }
        }

        private void HandleLanded()
        {
            System.Action slam = slamLanded;
            slamLanded = null;
            slam?.Invoke();

            // lastGroundY is still the ground we left: Landed fires before FixedUpdate refreshes it.
            float drop = lastGroundY - body.position.y;
            if (drop > safeFallHeight && health != null)
            {
                health.TakeFallDamage((drop - safeFallHeight) * fallDamagePerUnit * Script.World.Pacts.FallDamage);
                stunnedUntil = Time.time + hurtStunTime;
                // A jump pressed just before this landing would otherwise fire right now, through the stun.
                jumpBufferedUntil = 0f;
            }

            bool fell = Time.time - lastGroundedTime >= minFallTimeForSmoke;
            if ((jumpedSinceLastLanding || fell) && smokeAnimator != null)
            {
                smokeAnimator.transform.position = transform.position + smokeOffset;
                // Play, not SetTrigger: a trigger set while the puff was still playing stayed queued
                // and fired a second puff later, often while the player was already back in the air.
                smokeAnimator.Play(SmokeState, 0, 0f);
            }

            jumpedSinceLastLanding = false;
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            // Speed stays high for the whole dash so Run doesn't drop back to Idle mid-dash.
            bool isMoving = dashing || Mathf.Abs(horizontalInput) > inputDeadZone;
            animator.SetBool(GroundedParameter, controller.IsGrounded());
            animator.SetFloat(SpeedParameter, dashing ? dashSpeed : Mathf.Abs(horizontalInput) * runSpeed);
            animator.SetBool(JumpParameter, jumpAnimationRequested);
            jumpAnimationRequested = false;
            controller.SetWalkingSound(isMoving && controller.IsGrounded());
        }

        // Every enemy the dashing body touches (or is about to: the strike stops strikeGap short) is hit once.
        private void DamageEnemiesHitByDash()
        {
            Bounds self = SolidBounds(gameObject);
            Vector2 reach = new Vector2(self.size.x + 2f * (strikeGap + 0.2f), self.size.y);
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(self.center, reach, 0f))
            {
                Script.Enemy.EnemyRecieveDamage enemy = hit.GetComponentInParent<Script.Enemy.EnemyRecieveDamage>();
                if (enemy == null || !dashHits.Add(enemy))
                {
                    continue;
                }

                float damage = attack != null ? Random.Range(attack.MinDamage, attack.MaxDamage) : 10f;
                enemy.DealDamage(damage * dashHitDamageMultiplier);
                CameraFollow.Shake(0.1f, 0.12f);
            }
        }

        // Nearest living enemy, left or right, within range and at about the player's height.
        private bool FindStrikeTarget(float range, ref Bounds target)
        {
            Vector3 self = SolidBounds(gameObject).center;
            float nearest = float.MaxValue;
            bool found = false;
            foreach (Script.Enemy.EnemyRecieveDamage enemy in FindObjectsByType<Script.Enemy.EnemyRecieveDamage>())
            {
                Bounds bounds = SolidBounds(enemy.gameObject);
                float dx = Mathf.Abs(bounds.center.x - self.x);
                if (dx <= range && dx < nearest && Mathf.Abs(bounds.center.y - self.y) <= strikeHeightTolerance)
                {
                    nearest = dx;
                    target = bounds;
                    found = true;
                }
            }
            return found;
        }

        // The body collider (not trigger zones such as detection areas); just the position if there is none.
        private static Bounds SolidBounds(GameObject owner)
        {
            foreach (Collider2D collider in owner.GetComponents<Collider2D>())
            {
                if (!collider.isTrigger && collider.enabled)
                {
                    return collider.bounds;
                }
            }
            return new Bounds(owner.transform.position, Vector3.zero);
        }

        private void UpdateFacingDirection()
        {
            if (horizontalInput < -inputDeadZone)
            {
                transform.eulerAngles = new Vector3(0f, 180f, 0f);
            }
            else if (horizontalInput > inputDeadZone)
            {
                transform.eulerAngles = Vector3.zero;
            }
        }
    }
}
