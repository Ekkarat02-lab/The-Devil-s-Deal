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

        [Header("Stagger")]
        [Tooltip("This many hits and it drops its guard; hits while it is down don't count")]
        [SerializeField] private int staggerHits = 10;
        [SerializeField] private float staggerTime = 2.5f;
        [SerializeField] private Color staggerColor = new Color(0.5f, 0.55f, 0.75f);
        [SerializeField] private AudioClip staggerSound;

        [Header("Death")]
        [Tooltip("Seconds it shakes in place before it falls")]
        [SerializeField] private float deathTime = 1.2f;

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
        protected SpriteRenderer sprite;
        private AudioSource voice;
        private Collider2D[] playerBody;
        private Vector3 baseScale;
        private bool passingThroughPlayer;
        private bool fighting;
        private bool staggered;
        private float lastHealth;
        private int hitsTaken;
        private readonly Queue<int> recentMoves = new Queue<int>();

        // What it has learnt about the player, per boss, kept through the player's deaths (not after the game is closed):
        // how often each move was used and how often it hurt them.
        private class Memory
        {
            public int[] uses, hits;
            public int[,] usesWhen, hitsWhen; // the same, apart for each way of playing (Habit)
            public float lead = 0.5f;         // how far ahead of a running player it aims: 0 at them, 1 where they would be
        }

        private static readonly Dictionary<string, Memory> memories = new Dictionary<string, Memory>();
        private Memory memory;
        private float playerDistance; // about the last few seconds
        private float playerInAir;    // share of the last few seconds the player spent off the floor
        private Script.Player.PlayerMovement playerMoves;

        private const float JumpyShare = 0.4f;
        // How the player is playing right now, as a number 0..3: jumping a lot or not, keeping away or not. A move that
        // keeps hitting a jumper gets picked against a jumper, without anyone telling the boss which move that is.
        private int Habit => (playerInAir > JumpyShare ? 1 : 0) + (playerDistance > FarDistance ? 2 : 0);

        private const float FarDistance = 8f;
        private const float FarBonus = 2f, HealingBonus = 3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetAll() => memories.Clear();

        // Moves that reach a player who keeps away. They get picked more against one who does; the rest when the player heals.
        protected virtual bool IsRanged(int move) => false;

        protected abstract Func<IEnumerator>[] Moves { get; }
        protected abstract string DefaultTitle { get; }

        // Over the health bar: what its object is called in the scene, unless that is still the prefab's name.
        public string Title => name == GetType().Name ? DefaultTitle : name;

        protected float Health => damage.health;
        protected float Pace => (phaseTwo ? phaseTwoPace : 1f) * Script.ManagerGame.Difficulty.BossPace;
        protected bool PlayerAlive => player != null && player.gameObject.activeInHierarchy;
        // Not body.bounds: that lags behind until the next physics step after a turn.
        protected float BodyX => rigidbody2D.position.x + body.offset.x * transform.localScale.x;
        private Color RestColor => phaseTwo ? phaseTwoColor : Color.white;
        private bool Attacking => airborne || velocityX != 0f;
        private bool Passable => Attacking || staggered;

        protected virtual void Awake()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            body = GetComponent<BoxCollider2D>();
            damage = GetComponent<EnemyRecieveDamage>();
            sprite = GetComponentInChildren<SpriteRenderer>(); // on the body itself, or on a "Look" child (still pictures)
            animator = GetComponentInChildren<Animator>();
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
            playerMoves = target.GetComponent<Script.Player.PlayerMovement>();
            lastHealth = Health;
            playerDistance = Mathf.Abs(target.position.x - BodyX);
            if (!memories.TryGetValue(Title, out memory))
            {
                memory = new Memory { uses = new int[Moves.Length], hits = new int[Moves.Length], usesWhen = new int[4, Moves.Length], hitsWhen = new int[4, Moves.Length] };
                memories[Title] = memory;
            }
            if (damage.healthBar != null) damage.healthBar.SetActive(false);
            damage.healthBar = null; // the HUD shows a big one; this would give away where a vanished boss is
            StartCoroutine(Fight());
        }

        private void Update()
        {
            if (!fighting) return;
            if (Health < lastHealth && !staggered && ++hitsTaken >= staggerHits)
            {
                StopAllCoroutines();
                StartCoroutine(Stagger());
            }
            lastHealth = Health;
            if (PlayerAlive) playerDistance = Mathf.Lerp(playerDistance, Mathf.Abs(player.position.x - BodyX), Time.deltaTime / 3f);
            if (PlayerAlive && playerMoves != null) playerInAir = Mathf.Lerp(playerInAir, playerMoves.IsAirborne ? 1f : 0f, Time.deltaTime / 3f);
        }

        // For a jump that takes `seconds` to land: aims ahead of a player who is running, by as much as that has
        // worked before. It learns from every jump: a player who keeps running gets cut off, one who stops or turns
        // back is aimed at where they stand again.
        protected float AimAhead(float seconds)
        {
            float now = player.position.x;
            Rigidbody2D runner = player.GetComponent<Rigidbody2D>();
            float ahead = Mathf.Clamp(now + (runner != null ? runner.linearVelocity.x * seconds : 0f), room.min.x, room.max.x);
            if (Mathf.Abs(ahead - now) >= 1f) StartCoroutine(Judge(now, ahead, seconds));
            return Mathf.Lerp(now, ahead, memory.lead);
        }

        private IEnumerator Judge(float was, float ahead, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (!PlayerAlive) yield break;
            bool ranOn = Mathf.Abs(player.position.x - ahead) < Mathf.Abs(player.position.x - was);
            memory.lead = Mathf.Clamp01(memory.lead + (ranOn ? 0.2f : -0.2f));
        }

        private void FixedUpdate()
        {
            // Set every step, or the player could push the boss around (its body has no friction).
            if (!airborne) rigidbody2D.linearVelocity = new Vector2(velocityX, rigidbody2D.linearVelocity.y);
            if (passingThroughPlayer && !Passable && !OverlapsPlayer()) PassThroughPlayer(false);
        }

        private IEnumerator Fight()
        {
            FacePlayer();
            yield return Roar();
            yield return MoveAfterMove();
        }

        // The player's reward for pressing on: whatever it was doing ends, and it stands there to be hit.
        private IEnumerator Stagger()
        {
            staggered = true;
            Interrupt();
            PassThroughPlayer(true); // harmless while it is down, and it can't land on the player's head
            PlaySound(staggerSound);
            CameraFollow.HitStop(0.15f);
            CameraFollow.Shake(0.3f, 0.3f);
            Kneel();
            for (float t = 0f; t < staggerTime; t += Time.deltaTime)
            {
                sprite.color = Color.Lerp(staggerColor, RestColor, Mathf.PingPong(t * 2f, 0.6f));
                yield return null;
            }
            Interrupt();
            staggered = false;
            hitsTaken = 0;
            yield return MoveAfterMove();
        }

        // Beaten down, until Interrupt.
        protected virtual void Kneel()
        {
            animator.speed = 0f;
            SetShape(new Vector3(1.08f, 0.85f, 1f));
        }

        // Cut off in the middle of a move: back to standing (or falling) with nothing left of it.
        protected virtual void Interrupt()
        {
            velocityX = 0f;
            airborne = false;
            rigidbody2D.gravityScale = gravityScale;
            rigidbody2D.simulated = true;
            animator.SetBool(AttackParameter, false);
            animator.speed = 1f;
            sprite.color = RestColor;
            SetShape(Vector3.one);
        }

        // Called instead of being destroyed at once: in slow motion it drops to its knees (from the air too) and shakes;
        // "gone" then removes it and leaves the body or the explosion.
        public void Die(Action gone)
        {
            fighting = false;
            StopAllCoroutines();
            Interrupt();
            staggered = true;
            if (playerBody != null) PassThroughPlayer(true);
            foreach (BulletController shot in FindObjectsByType<BulletController>()) Destroy(shot.gameObject);
            StartCoroutine(Dying(gone));
        }

        private IEnumerator Dying(Action gone)
        {
            PlaySound(roarSound);
            Kneel();
            CameraFollow.HitStop(1f, 0.15f);
            CameraFollow.Shake(deathTime, 0.2f);
            float x = transform.position.x;
            for (float t = 0f; t < deathTime; t += Time.deltaTime)
            {
                sprite.color = Mathf.Repeat(t, 0.12f) < 0.06f ? Color.black : phaseTwoColor;
                float shake = Mathf.Sin(t * 70f) * Mathf.Lerp(0.05f, 0.3f, t / deathTime);
                transform.position = new Vector3(x + shake, transform.position.y, transform.position.z);
                yield return null;
            }
            CameraFollow.Shake(0.4f, 0.5f);
            gone();
        }

        private IEnumerator MoveAfterMove()
        {
            while (PlayerAlive)
            {
                if (!phaseTwo && damage.health <= damage.maxhealth * phaseTwoHealth)
                {
                    phaseTwo = true;
                    SpriteFx.Play(SpriteFx.Kind.Void, body.bounds.center, body.bounds.size.y * 1.8f, sprite, transform);
                    yield return Roar();
                }

                int move = ChooseMove(), habit = Habit;
                recentMoves.Enqueue(move);
                if (recentMoves.Count > Moves.Length / 2) recentMoves.Dequeue();
                int healthBefore = Script.Player.PlayerHealth.instance != null ? Script.Player.PlayerHealth.instance.CurrentHealth : 0;
                yield return Moves[move]();
                memory.uses[move]++;
                memory.usesWhen[habit, move]++;
                if (Script.Player.PlayerHealth.instance != null && Script.Player.PlayerHealth.instance.CurrentHealth < healthBefore)
                {
                    memory.hits[move]++;
                    memory.hitsWhen[habit, move]++;
                }

                // A player who starts to heal gets no rest.
                for (float t = 0f; t < recovery * Pace && !EnemyBrain.PlayerHealing; t += Time.deltaTime) yield return null;
            }
        }

        // Still a random pick, never one of the last few, but weighted: moves that hurt the player more often (most of all
        // while they played the way they play now), ranged ones
        // against a player who keeps away, close ones against a player who is healing.
        private int ChooseMove()
        {
            float total = 0f;
            float[] weights = new float[Moves.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                if (recentMoves.Contains(i)) continue;
                float hitRate = (memory.hits[i] + 1f) / (memory.uses[i] + 2f); // a move never tried counts as half
                // Against the way the player plays now: starts from the move's overall rate and moves off it with every use.
                hitRate = (memory.hitsWhen[Habit, i] + 2f * hitRate) / (memory.usesWhen[Habit, i] + 2f);
                weights[i] = 0.5f + 2f * hitRate;
                if (IsRanged(i) && playerDistance > FarDistance) weights[i] *= FarBonus;
                if (!IsRanged(i) && EnemyBrain.PlayerHealing) weights[i] *= HealingBonus;
                total += weights[i];
            }

            float pick = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                pick -= weights[i];
                if (weights[i] > 0f && pick <= 0f) return i;
            }
            for (int i = weights.Length - 1; i >= 0; i--) if (weights[i] > 0f) return i; // rounding
            return 0;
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
