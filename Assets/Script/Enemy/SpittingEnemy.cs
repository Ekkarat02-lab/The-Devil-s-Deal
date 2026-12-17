using UnityEngine;

namespace Script.Enemy
{
    // Worm: stays where it is and spits slow fireballs at the player it can see. They can be cut with the sword or jumped.
    // One still picture, so it rears up before each shot by stretching the child that holds it.
    [RequireComponent(typeof(EnemyRecieveDamage))]
    public class SpittingEnemy : MonoBehaviour
    {
        [SerializeField] private BulletController bulletPrefab;
        [SerializeField] private float bulletSpeed = 9f;
        [SerializeField] private float bulletScale = 0.35f;
        [SerializeField] private float interval = 2.4f;
        [SerializeField] private float sightRadius = 15f;
        [SerializeField] private Vector2 mouth = new Vector2(1f, 2.6f);

        private const float Windup = 0.6f;

        private SpriteRenderer look;
        private Vector3 lookScale;
        private Collider2D target;
        private float shootAt = float.PositiveInfinity;

        private void Awake()
        {
            look = GetComponentInChildren<SpriteRenderer>();
            lookScale = look.transform.localScale;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.GetComponent<Collider2D>();
        }

        private void Update()
        {
            bool sees = EnemySight.Sees((Vector2)transform.position + Vector2.up * mouth.y, target, sightRadius);
            if (!sees) shootAt = float.PositiveInfinity;
            else if (float.IsPositiveInfinity(shootAt)) shootAt = Time.time + Windup * 1.5f; // always time to react to the first one

            if (sees) look.flipX = target.bounds.center.x > transform.position.x; // the picture looks left
            if (Time.time >= shootAt) Shoot();

            float tall = shootAt - Time.time < Windup ? 1.25f : 1f + Mathf.Sin(Time.time * 3f) * 0.04f;
            float now = Mathf.Lerp(look.transform.localScale.y / lookScale.y, tall, Time.deltaTime * 10f);
            look.transform.localScale = new Vector3(lookScale.x / Mathf.Sqrt(now), lookScale.y * now, lookScale.z);
        }

        private void Shoot()
        {
            shootAt = Time.time + interval;
            Vector2 from = (Vector2)transform.position + new Vector2(look.flipX ? mouth.x : -mouth.x, mouth.y);
            BulletController bullet = Instantiate(bulletPrefab, from, Quaternion.identity);
            bullet.transform.localScale *= bulletScale;
            bullet.bulletSpeed = bulletSpeed;
            bullet.destroyDelay = sightRadius * 1.3f / bulletSpeed;
            bullet.Direction = ((Vector2)target.bounds.center - from).normalized;
            if (bullet.TryGetComponent(out Rigidbody2D flight)) flight.gravityScale = 0f;
        }
    }
}
