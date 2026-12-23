using UnityEngine;

namespace Script.Enemy
{
    // Hovers at its start position and flies at the player it can see, never further than the leash from home.
    // A ghost: its collider is a trigger, so it drifts home through walls instead of getting stuck behind them.
    // PlayerHealth deals the touch damage (tag Enemy); in the air it is also something to bounce on with the down slash.
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyRecieveDamage))]
    public class FlyingEnemy : MonoBehaviour, IDodger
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
            bool called = target != null && target.gameObject.activeInHierarchy && EnemyBrain.Alerted(body.position);
            bool healing = EnemyBrain.SeesHealing(body.position, target);
            float reach = healing ? leash * 1.5f : leash;
            if ((called || healing || EnemySight.Sees(body.position, target, sightRadius)) && Vector2.Distance(target.bounds.center, home) <= reach)
            {
                goal = target.bounds.center;
                // Another enemy is already at the player on this side: over their head to the other side first.
                float side = Mathf.Sign(body.position.x - goal.x);
                if (!healing && EnemyBrain.ShouldFlank(this, side)) goal += new Vector2(-side * 4f, 3.5f);
                EnemyBrain.Engage(this, side);
            }
            if (Script.World.CameraRoom.DoorAhead(body.position, goal.x - body.position.x)) goal.x = body.position.x; // not up to a doorway
            float pace = healing ? EnemyBrain.HealRush : 1f;

            // Slows down over the last unit, or it would shake around its home.
            Vector2 wanted = Time.time < restUntil ? Vector2.zero : Vector2.ClampMagnitude((goal - body.position) * speed, speed * pace);
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, wanted, acceleration * pace * Time.fixedDeltaTime);

            // The picture looks left.
            if (Mathf.Abs(goal.x - body.position.x) > 0.2f)
                transform.localScale = new Vector3(baseScale.x * (goal.x < body.position.x ? 1f : -1f), baseScale.y, baseScale.z);
        }

        // Darts back and up from a slash.
        public bool Dodge(float away)
        {
            body.linearVelocity = new Vector2(away * speed * 1.5f, speed * 0.6f);
            EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), body.position, EnemyFx.Soul, 12, 4f, 0.4f, -0.3f);
            damage.Dodged(0.35f);
            return true;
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
