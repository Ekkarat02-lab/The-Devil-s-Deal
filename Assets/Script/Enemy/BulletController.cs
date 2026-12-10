using UnityEngine;

namespace Script.Enemy
{
    public class BulletController : MonoBehaviour
    {
        public float bulletSpeed = 5f;
        public float destroyDelay = 3f;

        private void Start()
        {
            Rigidbody2D rigidbody2D = GetComponent<Rigidbody2D>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (rigidbody2D != null)
            {
                Vector2 direction = player != null
                    ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized
                    : (Vector2)transform.right;
                rigidbody2D.velocity = direction * bulletSpeed;
            }

            Destroy(gameObject, destroyDelay);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Destroy(gameObject);
        }
    }
}
