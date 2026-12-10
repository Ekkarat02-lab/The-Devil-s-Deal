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

        private const string GroundedParameter = "Grounded";
        private const string SpeedParameter = "Speed";
        private const string JumpParameter = "jump";
        private const string SmokeTrigger = "Smoke";
        private const string JumpState = "Base Layer.player_jump_part1";

        private float horizontalInput;
        private bool jumpAnimationRequested;
        private bool jumpedSinceLastLanding;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController2D>();
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (smokeAnimator == null)
            {
                Transform smokeTransform = transform.Find("Smoke");
                smokeAnimator = smokeTransform != null ? smokeTransform.GetComponent<Animator>() : null;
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

            controller.Jumped -= HandleJumped;
            controller.Landed -= HandleLanded;
            controller.SetWalkingSound(false);
        }

        private void Update()
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");

            if (Input.GetButtonDown("Jump"))
            {
                controller.TryJump();
            }

            UpdateAnimator();
            UpdateFacingDirection();
        }

        private void FixedUpdate()
        {
            controller.Move(horizontalInput * runSpeed, false);
            jumpAnimationRequested = false;
        }

        private void HandleJumped(bool isDoubleJump)
        {
            jumpedSinceLastLanding = true;
            jumpAnimationRequested = true;

            if (isDoubleJump && animator != null)
            {
                animator.Play(JumpState, 0, 0f);
            }
        }

        private void HandleLanded()
        {
            if (jumpedSinceLastLanding && smokeAnimator != null)
            {
                smokeAnimator.SetTrigger(SmokeTrigger);
            }

            jumpedSinceLastLanding = false;
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            bool isMoving = Mathf.Abs(horizontalInput) > inputDeadZone;
            animator.SetBool(GroundedParameter, controller.IsGrounded());
            animator.SetFloat(SpeedParameter, Mathf.Abs(horizontalInput) * runSpeed);
            animator.SetBool(JumpParameter, jumpAnimationRequested);
            controller.SetWalkingSound(isMoving && controller.IsGrounded());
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
