using System;
using System.Collections;
using System.Collections.Generic;
using Script.Enemy;
using Script.player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Script.World
{
    // What every boss shares: it waits for BossArena, then picks moves at random, each announced by its own colour,
    // never one of the last few again, and turns faster at half health. Subclasses only supply the moves.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(EnemyRecieveDamage))]
    public abstract class Boss : MonoBehaviour
    {
        [Header("Pace")]
        [Tooltip("Seconds of warning before a move")]
        [SerializeField] protected float windup = 0.8f;
        [Tooltip("Seconds standing still after a move: the player's chance to hit back")]
        [SerializeField] private float recovery = 1.1f;

        [Header("Phase 2")]
        [Range(0f, 1f)] [SerializeField] private float phaseTwoHealth = 0.5f;
        [Tooltip("Warnings and pauses are this much as long")]
        [SerializeField] private float phaseTwoPace = 0.65f;
        [SerializeField] private Color phaseTwoColor = new Color(1f, 0.65f, 0.65f);

        [Header("Body")]
        [SerializeField] protected float gravityScale = 5f;
        [SerializeField] private bool artFacesLeft = true;

        [Header("Sounds")]
        [SerializeField] private AudioClip roarSound;

        protected static readonly int AttackParameter = Animator.StringToHash("Attack");

        protected Rigidbody2D rigidbody2D;
        protected BoxCollider2D body;
        protected Animator animator;
        protected Transform player;
        protected Bounds room;
        protected float velocityX;
        protected bool airborne;
        protected bool phaseTwo;
        private EnemyRecieveDamage damage;
        private SpriteRenderer sprite;
        private AudioSource voice;
        private Collider2D[] playerBody;
        private Vector3 baseScale;
        private bool passingThroughPlayer;
        private bool fighting;
        private readonly Queue<int> recentMoves = new Queue<int>();

        protected abstract Func<IEnumerator>[] Moves { get; }

        protected float Health => damage.health;
        protected float Pace => phaseTwo ? phaseTwoPace : 1f;
        protected bool PlayerAlive => player != null && player.gameObject.activeInHierarchy;
        // Not body.bounds: that lags behind until the next physics step after a turn.
        protected float BodyX => rigidbody2D.position.x + body.offset.x * transform.localScale.x;
        private Color RestColor => phaseTwo ? phaseTwoColor : Color.white;
        private bool Attacking => airborne || velocityX != 0f;

        protected virtual void Awake()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            body = GetComponent<BoxCollider2D>();
            damage = GetComponent<EnemyRecieveDamage>();
            sprite = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            voice = gameObject.AddComponent<AudioSource>();
            baseScale = transform.localScale;
            rigidbody2D.gravityScale = gravityScale;
        }

        // arena: the inside of the boss room.
        public void BeginFight(Transform target, Bounds arena)
        {
            if (fighting) return;
            fighting = true;
            player = target;
            room = arena;
            playerBody = target.GetComponents<Collider2D>();
            StartCoroutine(Fight());
        }

        private void FixedUpdate()
        {
            // Set every step, or the player could push the boss around (its body has no friction).
            if (!airborne) rigidbody2D.linearVelocity = new Vector2(velocityX, rigidbody2D.linearVelocity.y);
            if (passingThroughPlayer && !Attacking && !OverlapsPlayer()) PassThroughPlayer(false);
        }

        private IEnumerator Fight()
        {
            FacePlayer();
            yield return Roar();

            while (PlayerAlive)
            {
                if (!phaseTwo && damage.health <= damage.maxhealth * phaseTwoHealth)
                {
                    phaseTwo = true;
                    yield return Roar();
                }

                int move;
                do move = Random.Range(0, Moves.Length); while (recentMoves.Contains(move));
                recentMoves.Enqueue(move);
                if (recentMoves.Count > Moves.Length / 2) recentMoves.Dequeue();
                yield return Moves[move]();
                yield return new WaitForSeconds(recovery * Pace);
            }
        }

        private IEnumerator Roar()
        {
            PlaySound(roarSound);
            CameraFollow.Shake(0.8f, 0.15f);
            yield return Warn(Color.black, 1f, Vector3.one * 1.08f);
        }

        protected void PlaySound(AudioClip clip)
        {
            if (clip != null) voice.PlayOneShot(clip);
        }

        // Blinks in the move's colour while the body changes shape, then back to normal as the move starts.
        protected IEnumerator Warn(Color color, float seconds, Vector3 stretch)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                sprite.color = Mathf.Repeat(t, 0.2f) < 0.12f ? color : RestColor;
                SetShape(Vector3.Lerp(Vector3.one, stretch, t / seconds));
                yield return null;
            }
            sprite.color = RestColor;
            SetShape(Vector3.one);
        }

        protected IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            SetAlpha(to);
        }

        private void SetAlpha(float alpha)
        {
            Color color = RestColor;
            color.a = alpha;
            sprite.color = color;
            if (damage.healthBar != null) damage.healthBar.SetActive(alpha > 0f); // it would give away where the boss is
        }

        protected float FacePlayer()
        {
            float direction = player.position.x < BodyX ? -1f : 1f;
            float before = BodyX;
            Vector3 scale = baseScale;
            scale.x = Mathf.Abs(baseScale.x) * (artFacesLeft ? -direction : direction);
            transform.localScale = scale;
            // The body sits beside the sprite's centre, so a plain flip would throw it sideways, into walls.
            KeepBodyAt(before);
            return direction;
        }

        private void SetShape(Vector3 stretch)
        {
            float before = BodyX;
            float feet = body.offset.y - body.size.y / 2f - body.edgeRadius;
            float oldHeight = transform.localScale.y;
            Vector3 scale = Vector3.Scale(baseScale, stretch);
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(transform.localScale.x);
            transform.localScale = scale;
            rigidbody2D.position += Vector2.up * (feet * (oldHeight - scale.y)); // feet stay on the floor
            KeepBodyAt(before);
        }

        protected void KeepBodyAt(float x)
        {
            rigidbody2D.position += Vector2.right * (x - BodyX);
        }

        // One hit, then the boss goes through: its solid body would carry the player along and crush them on the wall.
        // PlayerHealth gets the same collision and deals the damage.
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (Attacking && !passingThroughPlayer && collision.collider.CompareTag("Player")) PassThroughPlayer(true);
        }

        private void PassThroughPlayer(bool pass)
        {
            passingThroughPlayer = pass;
            foreach (Collider2D part in playerBody) Physics2D.IgnoreCollision(body, part, pass);
        }

        private bool OverlapsPlayer()
        {
            foreach (Collider2D part in playerBody)
            {
                if (part != null && part.enabled && part.bounds.Intersects(body.bounds)) return true;
            }
            return false;
        }
    }
}
