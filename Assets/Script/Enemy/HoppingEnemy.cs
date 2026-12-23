using UnityEngine;

namespace Script.Enemy
{
    // Slime: hops at the player it can see, otherwise about its start position. Never hops where there is no floor to land on.
    // One still picture, so the hop is shown by squashing and stretching the child that holds it.
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyRecieveDamage))]
    public class HoppingEnemy : MonoBehaviour, IDodger
    {
        [SerializeField] private float hopSpeed = 7f;
        [SerializeField] private float hopStrength = 17f;
        [SerializeField] private float rest = 0.9f;
        [SerializeField] private float sightRadius = 12f;
        [Tooltip("Never hops further than this from where it started")]
        [SerializeField] private float leash = 12f;

        private const float Windup = 0.3f;

        private Rigidbody2D body;
        private EnemyRecieveDamage damage;
        private Collider2D target;
        private Transform look;
        private Vector3 lookScale;
        private float homeX;
        private float nextHop;
        private bool grounded;
        private ContactFilter2D floor;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            damage = GetComponent<EnemyRecieveDamage>();
            look = GetComponentInChildren<SpriteRenderer>().transform;
            lookScale = look.localScale;
            homeX = transform.position.x;
            nextHop = Time.time + Random.Range(Windup, rest + Windup); // or a group would hop in step
            floor.SetLayerMask(LedgeCheck.DefaultGround);
            floor.SetNormalAngle(60f, 120f);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            bool wasGrounded = grounded;
            grounded = body.linearVelocity.y < 0.5f && body.IsTouching(floor);
            if (!grounded || damage.IsStaggered) return;

            if (!wasGrounded)
            {
                nextHop = Time.time + rest;
                if (Time.timeSinceLevelLoad > 1f) Dust(6, 2.5f); // not as everything settles after loading
            }
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            if (nextHop - Time.time > Windup && EnemyBrain.SeesHealing((Vector2)transform.position + Vector2.up, target)) nextHop = Time.time + Windup;
            if (Time.time >= nextHop) Hop();
        }

        private void Hop()
        {
            nextHop = Time.time + rest;
            float direction, pace = 1f;
            bool called = target != null && target.gameObject.activeInHierarchy &&
                (EnemyBrain.Alerted(transform.position) || EnemyBrain.SeesHealing((Vector2)transform.position + Vector2.up, target));
            if (called || EnemySight.Sees((Vector2)transform.position + Vector2.up, target, sightRadius))
            {
                // Lands on the player, or where they will be if they keep running: the hop used to be one fixed length,
                // and sailed over a player who stood close. More of the lead the better the player does.
                float air = 2f * hopStrength / (-Physics2D.gravity.y * body.gravityScale);
                float aimX = target.bounds.center.x;
                if (target.attachedRigidbody != null) aimX += target.attachedRigidbody.linearVelocity.x * air * 0.5f * EnemyBrain.Skill;
                direction = Mathf.Sign(aimX - transform.position.x);
                pace = Mathf.Clamp(Mathf.Abs(aimX - transform.position.x) / (air * hopSpeed), 0.4f, 1.3f);
                if (!CanLand(direction, pace) && !CanLand(direction, pace = 0.4f)) direction = 0f; // still hops, to show that it has seen the player
                EnemyBrain.Engage(this, -Mathf.Sign(target.bounds.center.x - transform.position.x));
            }
            else
            {
                direction = Random.value < 0.5f ? -1f : 1f;
                if (!CanLand(direction)) direction = -direction;
                if (!CanLand(direction)) return;
            }
            body.linearVelocity = new Vector2(direction * hopSpeed * pace, hopStrength);
        }

        // A short hop back from a slash.
        public bool Dodge(float away)
        {
            if (!grounded || !CanLand(away)) return false;
            body.linearVelocity = new Vector2(away * hopSpeed * 1.4f, hopStrength * 0.6f);
            Dust(12, 4f);
            damage.Dodged(0.35f);
            grounded = false;
            nextHop = Time.time + rest;
            return true;
        }

        private void Dust(int count, float speed)
        {
            Bounds own = GetComponent<Collider2D>().bounds;
            EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), new Vector2(own.center.x, own.min.y), EnemyFx.Dust, count, speed, 0.4f, 1f);
        }

        private bool CanLand(float direction, float pace = 1f)
        {
            float reach = hopSpeed * pace * 2f * hopStrength / (-Physics2D.gravity.y * body.gravityScale);
            Vector2 from = (Vector2)transform.position + Vector2.up;
            Vector2 landing = from + Vector2.right * (direction * reach);
            // Pushed outside the leash by another enemy, it may still hop back.
            return Mathf.Abs(landing.x - homeX) <= Mathf.Max(leash, Mathf.Abs(from.x - homeX)) && !Script.World.SafeZone.Covers(landing) &&
                !Script.World.CameraRoom.DoorAhead(from, direction, reach) &&
                !EnemySight.Blocked(from, Vector2.right * direction, reach + 1.5f, target) &&
                EnemySight.Blocked(landing, Vector2.down, 2f, target);
        }

        private void Update()
        {
            float tall = 1f + Mathf.Sin(Time.time * 4f) * 0.04f;
            if (!grounded) tall = 1f + Mathf.Clamp(Mathf.Abs(body.linearVelocity.y) * 0.02f, 0f, 0.35f);
            else if (nextHop - Time.time < Windup) tall = 0.7f;
            float now = Mathf.Lerp(look.localScale.y / lookScale.y, tall, Time.deltaTime * 14f);
            look.localScale = new Vector3(lookScale.x / Mathf.Sqrt(now), lookScale.y * now, lookScale.z);
        }
    }
}
