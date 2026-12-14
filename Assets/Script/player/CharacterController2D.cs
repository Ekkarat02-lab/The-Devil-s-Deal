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
        [SerializeField] private bool airControl = false;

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
        private float lastGroundedTime = float.NegativeInfinity;
        private bool groundJumpAvailable;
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
            PhysicsMaterial2D noFriction = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
            {
                if (box.isTrigger)
                {
                    continue;
                }

                // edgeRadius grows the box outwards, so shrink it by the same amount to keep the outer size.
                float radius = Mathf.Min(colliderEdgeRadius, box.size.x * 0.25f, box.size.y * 0.25f);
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

            if (grounded || airControl)
            {
                float smoothedHorizontalSpeed = Mathf.SmoothDamp(
                    rigidbody2D.linearVelocity.x,
                    horizontalInput,
                    ref horizontalVelocity,
                    movementSmoothing);

                rigidbody2D.linearVelocity = new Vector2(smoothedHorizontalSpeed, rigidbody2D.linearVelocity.y);
            }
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

            if (currentDoubleJumps >= maxDoubleJumps)
            {
                return false;
            }

            currentDoubleJumps++;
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
            rigidbody2D.linearVelocity = new Vector2(rigidbody2D.linearVelocity.x, 0f);
            rigidbody2D.AddForce(Vector2.up * jumpForce);
        }
    }
}
