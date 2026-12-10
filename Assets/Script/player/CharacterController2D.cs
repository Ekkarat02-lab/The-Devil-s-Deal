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

        public AudioSource walkingSound;
        public event Action<bool> Jumped;
        public event Action Landed;

        private const float GroundedRadius = 0.2f;
        private const float CeilingRadius = 0.2f;

        private Rigidbody2D rigidbody2D;
        private float horizontalVelocity;
        private bool grounded;
        private bool wasGrounded;
        private int currentDoubleJumps;

        private void Awake()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            UpdateGroundedState();
        }

        private void FixedUpdate()
        {
            UpdateGroundedState();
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
                    rigidbody2D.velocity.x,
                    horizontalInput,
                    ref horizontalVelocity,
                    movementSmoothing);

                rigidbody2D.velocity = new Vector2(smoothedHorizontalSpeed, rigidbody2D.velocity.y);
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
            if (grounded)
            {
                PerformJump();
                Jumped?.Invoke(false);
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

        private void UpdateGroundedState()
        {
            wasGrounded = grounded;
            grounded = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, GroundedRadius, whatIsGround) != null;

            if (!grounded)
            {
                return;
            }

            currentDoubleJumps = 0;

            if (!wasGrounded)
            {
                Landed?.Invoke();
            }
        }

        private void PerformJump()
        {
            rigidbody2D.velocity = new Vector2(rigidbody2D.velocity.x, 0f);
            rigidbody2D.AddForce(Vector2.up * jumpForce);
        }
    }
}
