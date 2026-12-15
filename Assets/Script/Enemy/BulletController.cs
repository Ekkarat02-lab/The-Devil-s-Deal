using UnityEngine;

namespace Script.Enemy
{
    public class BulletController : MonoBehaviour
    {
        public float bulletSpeed = 5f;
        public float destroyDelay = 3f;
        // Set by DevilBoss for its aimed shots and floor waves; zero = aim at the player.
        public Vector2 Direction { get; set; }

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

            Destroy(gameObject, destroyDelay);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // The player's slash cuts bullets. (It used to do this through a solid collider on HitArea,
            // which was turned off because it also shoved the player and enemies around.)
            if (other.GetComponentInParent<Script.PlayerAttack.TestProjectile>() != null ||
                other.GetComponentInParent<Script.PlayerAttack.GrowingSlash>() != null)
            {
                Destroy(gameObject);
                return;
            }

            // Pass through trigger zones (Checkpoint, scene exits, pickups); only solid things stop a bullet.
            if (other.isTrigger)
            {
                return;
            }

            Destroy(gameObject);
        }
    }
}
