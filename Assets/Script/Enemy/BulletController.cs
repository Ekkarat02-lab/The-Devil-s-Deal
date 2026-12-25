using UnityEngine;

namespace Script.Enemy
{
    public class BulletController : MonoBehaviour
    {
        public float bulletSpeed = 5f;
        public float destroyDelay = 3f;
        // Set by DevilBoss for its aimed shots and floor waves; zero = aim at the player.
        public Vector2 Direction { get; set; }
        [Tooltip("Streak behind it and sparks where it breaks, unless its shooter gave it its own")]
        public Color trailColor = new Color(1f, 0.55f, 0.15f);

        private static readonly Color MirrorColor = new Color(0.6f, 0.9f, 1f);
        private const float MirrorDamage = 25f;
        private bool reflected;
        private Collider2D own;

        private void Start()
        {
            Rigidbody2D rigidbody2D = GetComponent<Rigidbody2D>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            // Bullets spawn inside the shooter (redblade fires from its own centre) and were destroyed on frame 1.
            Collider2D[] ownColliders = GetComponentsInChildren<Collider2D>();
            foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
            {
                foreach (Collider2D enemyCollider in enemy.GetComponents<Collider2D>())
                {
                    foreach (Collider2D own in ownColliders)
                    {
                        Physics2D.IgnoreCollision(own, enemyCollider);
                    }
                }
            }

            if (rigidbody2D != null)
            {
                Vector2 direction = Direction != Vector2.zero ? Direction : player != null
                    ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized
                    : (Vector2)transform.right;
                rigidbody2D.linearVelocity = direction * bulletSpeed;
            }

            if (destroyDelay >= 0.3f) EnemyFx.Trail(gameObject, trailColor); // not on a slash that is gone at once
            Destroy(gameObject, destroyDelay);
        }

        // Mirror Blade: back the way it came, faster, harmless to the player and hurting the first enemy it meets.
        private void Reflect(Collider2D slash)
        {
            if (!TryGetComponent(out Rigidbody2D flight)) return;
            reflected = true;
            gameObject.tag = "Untagged"; // PlayerHealth only takes hits from "Enemy"
            Vector2 back = flight.linearVelocity.sqrMagnitude > 0.01f ? -flight.linearVelocity : (Vector2)(transform.position - slash.bounds.center);
            flight.gravityScale = 0f;
            flight.linearVelocity = back.normalized * Mathf.Max(bulletSpeed, 8f) * 1.3f;
            own = GetComponent<Collider2D>();
            foreach (Collider2D part in GameObject.FindGameObjectWithTag("Player").GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(own, part);
            if (TryGetComponent(out TrailRenderer trail)) trail.startColor = MirrorColor;
            EnemyFx.Burst(GetComponent<SpriteRenderer>(), transform.position, MirrorColor, 14, 6f, 0.3f);
            Destroy(gameObject, 2f);
        }

        // Shots ignore the bodies of enemies (Start), so a reflected one looks for them itself.
        private void FixedUpdate()
        {
            if (!reflected || own == null) return;
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(own.bounds.center, own.bounds.size, 0f))
            {
                EnemyRecieveDamage enemy = hit.GetComponentInParent<EnemyRecieveDamage>();
                if (enemy == null || hit.isTrigger) continue;
                enemy.DealDamage(MirrorDamage * Script.ManagerGame.Inventory.DamageScale);
                Break();
                return;
            }
        }

        private void Break()
        {
            Color color = TryGetComponent(out TrailRenderer trail) ? trail.startColor : trailColor;
            EnemyFx.Burst(GetComponent<SpriteRenderer>(), transform.position, color, 10, 4f, 0.3f);
            // Real shots only (they have a trail): fire for the red ones, a splash in the shot's own colour for spit and venom.
            if (trail != null && color.r > color.g && color.r > color.b)
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Fire, transform.position, 2.5f, GetComponent<SpriteRenderer>());
            else if (trail != null)
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Water, transform.position, 2.5f, GetComponent<SpriteRenderer>()).color = Color.Lerp(color, Color.white, 0.4f);
            Destroy(gameObject);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Break();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // The player's slash cuts bullets. (It used to do this through a solid collider on HitArea,
            // which was turned off because it also shoved the player and enemies around.)
            if (other.GetComponentInParent<Script.PlayerAttack.TestProjectile>() != null ||
                other.GetComponentInParent<Script.PlayerAttack.GrowingSlash>() != null)
            {
                if (Script.ManagerGame.Charms.ReflectsShots && !reflected) Reflect(other);
                else if (!reflected) Break();
                return;
            }

            // Pass through trigger zones (Checkpoint, scene exits, pickups); only solid things stop a bullet.
            if (other.isTrigger)
            {
                return;
            }

            Break();
        }
    }
}
