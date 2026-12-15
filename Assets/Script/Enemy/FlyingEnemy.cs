using UnityEngine;

namespace Script.Enemy
{
    // Hovers at its start position and flies at the player it can see, never further than the leash from home.
    // A ghost: its collider is a trigger, so it drifts home through walls instead of getting stuck behind them.
    // PlayerHealth deals the touch damage (tag Enemy); in the air it is also something to bounce on with the down slash.
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyRecieveDamage))]
    public class FlyingEnemy : MonoBehaviour
    {
        [SerializeField] private float speed = 6f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float sightRadius = 12f;
        [Tooltip("Gives up when the player is further than this from where it started")]
        [SerializeField] private float leash = 12f;
        [Tooltip("Seconds it hangs back after touching the player")]
        [SerializeField] private float restAfterHit = 0.8f;
        [SerializeField] private float bobHeight = 0.6f;

        private Rigidbody2D body;
        private EnemyRecieveDamage damage;
        private Collider2D target;
        private Vector2 home;
        private Vector3 baseScale;
        private float restUntil;
        private static readonly RaycastHit2D[] wall = new RaycastHit2D[1];

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            damage = GetComponent<EnemyRecieveDamage>();
            home = body.position;
            baseScale = transform.localScale;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            if (damage.IsStaggered) return;

            Vector2 goal = home + Vector2.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
            if (SeesPlayer()) goal = target.bounds.center;

            // Slows down over the last unit, or it would shake around its home.
            Vector2 wanted = Time.time < restUntil ? Vector2.zero : Vector2.ClampMagnitude((goal - body.position) * speed, speed);
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, wanted, acceleration * Time.fixedDeltaTime);

            // The picture looks left.
            if (Mathf.Abs(goal.x - body.position.x) > 0.2f)
                transform.localScale = new Vector3(baseScale.x * (goal.x < body.position.x ? 1f : -1f), baseScale.y, baseScale.z);
        }

        private bool SeesPlayer()
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            Vector2 player = target.bounds.center;
            ContactFilter2D walls = new ContactFilter2D { useTriggers = false };
            walls.SetLayerMask(LedgeCheck.DefaultGround);
            if (Vector2.Distance(player, body.position) > sightRadius || Vector2.Distance(player, home) > leash) return false;
            // The player is on the Default layer like some walls: reaching them first means nothing is in between.
            return Physics2D.Linecast(body.position, player, walls, wall) == 0 || wall[0].collider == target;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Player") && Time.time >= restUntil)
            {
                restUntil = Time.time + restAfterHit;
                body.linearVelocity = (body.position - (Vector2)other.bounds.center).normalized * speed;
            }
        }
    }
}
