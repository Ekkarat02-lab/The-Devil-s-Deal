using System.Collections;
using Script.Enemy;
using Script.player;
using UnityEngine;

namespace Script.World
{
    // Boss version of the Devil (Prefab/Enemy/DevilBoss). Three moves, each announced by its own colour:
    //   yellow = fireballs one after another, red = charge across the room, blue = leap onto the player with two floor waves.
    // From half health: shorter warnings, more fireballs, and charge and leap come twice in a row.
    // Starts when BossArena calls BeginFight.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(EnemyRecieveDamage))]
    public class DevilBoss : MonoBehaviour
    {
        private enum Move { Volley, Charge, Leap }

        [Header("Pace")]
        [Tooltip("Seconds of warning before a move")]
        [SerializeField] private float windup = 0.8f;
        [Tooltip("Seconds standing still after a move: the player's chance to hit back")]
        [SerializeField] private float recovery = 1.1f;
        [Tooltip("Extra seconds stunned after a charge ends in a wall")]
        [SerializeField] private float wallStun = 0.8f;

        [Header("Phase 2")]
        [Range(0f, 1f)] [SerializeField] private float phaseTwoHealth = 0.5f;
        [Tooltip("Warnings and pauses are this much as long")]
        [SerializeField] private float phaseTwoPace = 0.65f;
        [SerializeField] private Color phaseTwoColor = new Color(1f, 0.65f, 0.65f);

        [Header("Moves")]
        [SerializeField] private GameObject fireballPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireballSpeed = 14f;
        [SerializeField] private float fireballScale = 0.5f;
        [Tooltip("Seconds between two fireballs: about one jump, so each can be jumped in turn")]
        [SerializeField] private float shotInterval = 0.95f;
        [Tooltip("Fireballs aim this high above the floor")]
        [SerializeField] private float aimHeight = 1.5f;
        [SerializeField] private float chargeSpeed = 16f;
        [SerializeField] private float leapTime = 0.9f;
        [SerializeField] private float gravityScale = 5f;

        private static readonly Color VolleyColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color ChargeColor = new Color(1f, 0.15f, 0.1f);
        private static readonly Color LeapColor = new Color(0.3f, 0.6f, 1f);
        private static readonly int AttackParameter = Animator.StringToHash("Attack");

        private Rigidbody2D rigidbody2D;
        private BoxCollider2D body;
        private EnemyRecieveDamage damage;
        private SpriteRenderer sprite;
        private Animator animator;
        private Transform player;
        private Collider2D[] playerBody;
        private ContactFilter2D floorFilter;
        private Vector3 baseScale;
        private float velocityX;
        private bool airborne;
        private bool passingThroughPlayer;
        private bool fighting;
        private bool phaseTwo;
        private Move? lastMove;

        private float Pace => phaseTwo ? phaseTwoPace : 1f;
        private Color RestColor => phaseTwo ? phaseTwoColor : Color.white;
        private bool PlayerAlive => player != null && player.gameObject.activeInHierarchy;
        // Not body.bounds: that lags behind until the next physics step after a turn.
        private float BodyX => rigidbody2D.position.x + body.offset.x * transform.localScale.x;

        private void Awake()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            body = GetComponent<BoxCollider2D>();
            damage = GetComponent<EnemyRecieveDamage>();
            sprite = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            baseScale = transform.localScale;
            rigidbody2D.gravityScale = gravityScale;

            floorFilter = new ContactFilter2D { useTriggers = false };
            floorFilter.SetLayerMask(LedgeCheck.DefaultGround);
            floorFilter.SetNormalAngle(45f, 135f);
        }

        public void BeginFight(Transform target)
        {
            if (fighting) return;
            fighting = true;
            player = target;
            playerBody = target.GetComponents<Collider2D>();
            StartCoroutine(Fight());
        }

        private void FixedUpdate()
        {
            // Set every step, or the player could push the boss around (its body has no friction).
            if (!airborne) rigidbody2D.linearVelocity = new Vector2(velocityX, rigidbody2D.linearVelocity.y);
            if (passingThroughPlayer && !Attacking && !OverlapsPlayer()) PassThroughPlayer(false);
        }

        private bool Attacking => airborne || velocityX != 0f;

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

                Move move;
                do move = (Move)Random.Range(0, 3); while (move == lastMove); // never the same twice running
                lastMove = move;

                if (move == Move.Volley)
                {
                    yield return Volley();
                }
                else
                {
                    for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++)
                    {
                        yield return move == Move.Charge ? Charge() : Leap();
                    }
                }

                yield return new WaitForSeconds(recovery * Pace);
            }
        }

        private IEnumerator Roar()
        {
            CameraFollow.Shake(0.8f, 0.15f);
            yield return Warn(Color.black, 1f, Vector3.one * 1.08f);
        }

        // Blinks in the move's colour while the body changes shape, then back to normal as the move starts.
        private IEnumerator Warn(Color color, float seconds, Vector3 stretch)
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

        private IEnumerator Volley()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            yield return Warn(VolleyColor, windup * Pace, Vector3.one);

            for (int i = 0; i < (phaseTwo ? 5 : 3) && PlayerAlive; i++)
            {
                FacePlayer();
                // Always at someone standing on the floor, even while the player is in the air: then every shot can be jumped.
                Vector2 aim = new Vector2(player.position.x, body.bounds.min.y + aimHeight);
                Shoot(firePoint.position, (aim - (Vector2)firePoint.position).normalized);
                yield return new WaitForSeconds(shotInterval * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Charge()
        {
            float direction = FacePlayer();
            velocityX = -direction * 1.5f; // leans back first
            yield return Warn(ChargeColor, windup * Pace, new Vector3(0.92f, 1.04f, 1f));

            velocityX = direction * chargeSpeed;
            float giveUpAt = Time.time + 4f;
            yield return new WaitForFixedUpdate();
            while (!LedgeCheck.Blocked(body, direction, LedgeCheck.DefaultGround) && Time.time < giveUpAt)
            {
                yield return new WaitForFixedUpdate();
            }

            velocityX = 0f;
            CameraFollow.Shake(0.3f, 0.3f);
            yield return new WaitForSeconds(wallStun * Pace);
        }

        private IEnumerator Leap()
        {
            FacePlayer();
            yield return Warn(LeapColor, windup * Pace, new Vector3(1.1f, 0.8f, 1f));

            // Lands where the player stood when it took off: moving away is enough to dodge.
            airborne = true;
            float gravity = -Physics2D.gravity.y * gravityScale;
            rigidbody2D.linearVelocity = new Vector2((player.position.x - BodyX) / leapTime, gravity * leapTime / 2f);
            yield return new WaitForSeconds(leapTime / 2f); // on the way up it still touches the floor it left
            float giveUpAt = Time.time + 3f;
            while (!rigidbody2D.IsTouching(floorFilter) && Time.time < giveUpAt)
            {
                yield return new WaitForFixedUpdate();
            }
            airborne = false;

            CameraFollow.Shake(0.3f, 0.35f);
            Bounds own = body.bounds;
            float height = fireballPrefab.GetComponent<BoxCollider2D>().size.y * fireballScale;
            Vector2 floor = new Vector2(own.center.x, own.min.y + height / 2f + 0.15f);
            Shoot(floor, Vector2.left);
            Shoot(floor, Vector2.right);
            yield return new WaitForSeconds(0.3f);
        }

        private void Shoot(Vector2 from, Vector2 direction)
        {
            GameObject fireball = Instantiate(fireballPrefab, from, Quaternion.identity);
            fireball.transform.localScale *= fireballScale;
            fireball.GetComponent<Rigidbody2D>().gravityScale = 0f;
            BulletController bullet = fireball.GetComponent<BulletController>();
            bullet.Direction = direction;
            bullet.bulletSpeed = fireballSpeed;
            bullet.destroyDelay = 3f;
        }

        private float FacePlayer()
        {
            float direction = player.position.x < BodyX ? -1f : 1f;
            float before = BodyX;
            Vector3 scale = baseScale;
            scale.x = Mathf.Abs(baseScale.x) * -direction; // drawn facing left
            transform.localScale = scale;
            // The body sits beside the sprite's centre, so a plain flip would throw it 4 units sideways, into walls.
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

        private void KeepBodyAt(float x)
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
