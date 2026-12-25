using System;
using UnityEngine;

namespace Script.player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CharacterController2D : MonoBehaviour
    {
        [Header("Movement Parameters")]
        [SerializeField] private float jumpForce = 400f;
        [Range(0f, 0.3f)] [SerializeField] private float movementSmoothing = 0.05f;
        [Tooltip("Letting go of jump while rising keeps this much of the upward speed: a tap is a hop, holding is a full jump")]
        [Range(0f, 1f)] [SerializeField] private float jumpCutFactor = 0.45f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Transform ceilingCheck;
        [SerializeField] private Collider2D crouchDisableCollider;
        [SerializeField] private int maxDoubleJumps = 1;
        [Tooltip("Coyote time: seconds after walking off a ledge that a jump still counts as a ground jump")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("Rounds the corners of the player's box so it slides over seams between ground pieces")]
        [SerializeField] private float colliderEdgeRadius = 0.15f;

        [Header("Wall (once the Climbing Claws are found)")]
        [SerializeField] private float wallSlideSpeed = 4f;
        [Tooltip("Speed away from the wall on a wall jump")]
        [SerializeField] private float wallJumpPush = 13f;
        [Tooltip("Seconds before the player can steer back to the wall")]
        [SerializeField] private float wallJumpTime = 0.14f;

        public AudioSource walkingSound;
        // true = the jump started in the air (double jump or coyote jump), where the Animator's
        // "jump && Grounded" transition can't fire and the jump pose must be played directly.
        public event Action<bool> Jumped;
        public event Action Landed;

        private const float GroundedRadius = 0.2f;
        private const float CeilingRadius = 0.2f;

        private Rigidbody2D rigidbody2D;
        private float horizontalVelocity;
        private bool grounded;
        private bool awaitingTakeoff;
        private int currentDoubleJumps;
        public bool DoubleJumpUnlocked { get; set; } = true; // WorldPickup takes it away until found
        // Only WorldPickup gives it: Level_1-5 were not built for climbing.
        public bool WallJumpUnlocked { get; set; }
        public bool WallSliding { get; private set; }
        private float wallSide;
        private float lastWallTime = float.NegativeInfinity;
        private float steerAgainAt;
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];
        private float lastGroundedTime = float.NegativeInfinity;
        private bool groundJumpAvailable;
        private bool jumpRising;
        public float JumpSpeed => jumpForce * Time.fixedDeltaTime / rigidbody2D.mass;
        private readonly Collider2D[] groundHits = new Collider2D[32];
        private ContactFilter2D groundFilter;

        private void Awake()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            groundFilter.SetLayerMask(whatIsGround);
            groundFilter.useTriggers = false;
            SmoothBodyCollider();
            UpdateGroundedState();
        }

        // Floors are separate boxes laid end to end, a few hundredths apart in height (Level_1: y -8.07 / -8.13 / -8.06).
        // The square corner of the player's box caught on every seam and stopped the walk. Rounded corners ride over
        // the seams; zero friction also stops the player sticking to walls when pushing into them in the air.
        private void SmoothBodyCollider()
        {
            SmoothBoxColliders(GetComponents<BoxCollider2D>(), colliderEdgeRadius);
        }

        // Also used by enemies (EnemyRecieveDamage), whose box bodies caught on the same seams.
        public static void SmoothBoxColliders(BoxCollider2D[] boxes, float edgeRadius)
        {
            PhysicsMaterial2D noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            foreach (BoxCollider2D box in boxes)
            {
                if (box.isTrigger)
                {
                    continue;
                }

                // edgeRadius grows the box outwards, so shrink it by the same amount to keep the outer size.
                float radius = Mathf.Min(edgeRadius, box.size.x * 0.25f, box.size.y * 0.25f);
                box.size -= Vector2.one * (2f * radius);
                box.edgeRadius = radius;
                box.sharedMaterial = noFriction;
            }
        }

        public void UpdateGroundedState()
        {
            bool touchingGround = false;
            if (groundCheck != null)
            {
                int count = Physics2D.OverlapCircle(groundCheck.position, GroundedRadius, groundFilter, groundHits);
                for (int i = 0; i < count; i++)
                {
                    if (groundHits[i].attachedRigidbody != rigidbody2D && !groundHits[i].transform.IsChildOf(transform))
                    {
                        touchingGround = true;
                        break;
                    }
                }
            }

            if (awaitingTakeoff)
            {
                if (!touchingGround || rigidbody2D.linearVelocity.y <= 0f) awaitingTakeoff = false;
                else return;
            }

            bool wasGrounded = grounded;
            grounded = touchingGround && rigidbody2D.linearVelocity.y <= 0.01f;
            if (grounded)
            {
                currentDoubleJumps = 0;
                lastGroundedTime = Time.time;
                groundJumpAvailable = true;
                if (!wasGrounded) Landed?.Invoke();
            }
        }

        public void Move(float horizontalInput, bool crouch)
        {
            if (!crouch && ceilingCheck != null && Physics2D.OverlapCircle(ceilingCheck.position, CeilingRadius, whatIsGround))
            {
                crouch = true;
            }

            if (Time.time < steerAgainAt) return;

            // Same on the ground and in the air: full control over where a jump lands.
            float smoothedHorizontalSpeed = Mathf.SmoothDamp(
                rigidbody2D.linearVelocity.x,
                horizontalInput,
                ref horizontalVelocity,
                movementSmoothing);

            rigidbody2D.linearVelocity = new Vector2(smoothedHorizontalSpeed, rigidbody2D.linearVelocity.y);
            UpdateWall(horizontalInput);
        }

        // Pushing against a wall in the air: slides down it slowly and can jump off it, as often as it likes.
        private void UpdateWall(float horizontalInput)
        {
            WallSliding = false;
            if (!WallJumpUnlocked || grounded || Mathf.Abs(horizontalInput) < 0.1f || !TouchesWall(Mathf.Sign(horizontalInput))) return;

            wallSide = Mathf.Sign(horizontalInput);
            lastWallTime = Time.time;
            if (rigidbody2D.linearVelocity.y > 0f) return;

            WallSliding = true;
            currentDoubleJumps = 0;
            rigidbody2D.linearVelocity = new Vector2(rigidbody2D.linearVelocity.x, Mathf.Max(rigidbody2D.linearVelocity.y, -wallSlideSpeed));
        }

        private bool TouchesWall(float side)
        {
            ContactFilter2D walls = new ContactFilter2D { useTriggers = false };
            walls.SetLayerMask(LedgeCheck.DefaultGround);
            int count = rigidbody2D.Cast(new Vector2(side, 0f), walls, wallHits, 0.15f);
            for (int i = 0; i < count; i++)
            {
                if (Mathf.Abs(wallHits[i].normal.x) > 0.9f && !wallHits[i].collider.usedByEffector) return true;
            }
            return false;
        }

        public void Move(float horizontalInput, bool crouch, bool jump)
        {
            Move(horizontalInput, crouch);

            if (jump)
            {
                TryJump();
            }
        }

        public bool TryJump()
        {
            // Coyote time: just walked off a ledge, so this is still the ground jump and the double jump stays available.
            bool inCoyoteTime = groundJumpAvailable && Time.time - lastGroundedTime <= coyoteTime;
            if (grounded || inCoyoteTime)
            {
                bool fromAir = !grounded;
                groundJumpAvailable = false;
                grounded = false;
                awaitingTakeoff = true;
                PerformJump();
                Jumped?.Invoke(fromAir);
                return true;
            }

            if (Time.time - lastWallTime <= coyoteTime)
            {
                lastWallTime = float.NegativeInfinity;
                WallSliding = false;
                currentDoubleJumps = 0;
                steerAgainAt = Time.time + wallJumpTime;
                PerformJump();
                rigidbody2D.linearVelocity = new Vector2(-wallSide * wallJumpPush, rigidbody2D.linearVelocity.y);
                Jumped?.Invoke(true);
                return true;
            }

            // The Pact of Wings gives its jump even before the Double Jump is found.
            if (currentDoubleJumps >= (DoubleJumpUnlocked ? maxDoubleJumps : 0) + Script.World.Pacts.ExtraJumps)
            {
                return false;
            }

            currentDoubleJumps++;
            Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Wind, transform.position + Vector3.down * 1.5f, 3.6f, GetComponent<SpriteRenderer>());
            PerformJump();
            Jumped?.Invoke(true);
            return true;
        }

        public bool IsGrounded()
        {
            return grounded;
        }

        public void SetWalkingSound(bool shouldPlay)
        {
            if (walkingSound == null)
            {
                return;
            }

            if (shouldPlay && !walkingSound.isPlaying)
            {
                walkingSound.Play();
            }
            else if (!shouldPlay && walkingSound.isPlaying)
            {
                walkingSound.Stop();
            }
        }

        private void PerformJump()
        {
            // The speed jumpForce gives in one physics step, set directly so CutJump can shorten it in the same step.
            rigidbody2D.linearVelocity = new Vector2(rigidbody2D.linearVelocity.x, JumpSpeed);
            jumpRising = true;
        }

        // Call every physics step while jump is not held. Works once per jump, and never on a bounce or knockback.
        public void CutJump()
        {
            if (!jumpRising)
            {
                return;
            }

            jumpRising = false;
            if (rigidbody2D.linearVelocity.y > 0f)
            {
                rigidbody2D.linearVelocity = new Vector2(rigidbody2D.linearVelocity.x, rigidbody2D.linearVelocity.y * jumpCutFactor);
            }
        }

        // Thrown by something other than a jump: the down slash's bounce, an enemy's hit.
        public void Launch(Vector2 velocity, bool refreshDoubleJump)
        {
            rigidbody2D.linearVelocity = velocity;
            horizontalVelocity = 0f;
            steerAgainAt = 0f;
            jumpRising = false;
            if (refreshDoubleJump) currentDoubleJumps = 0;
        }
    }
}
