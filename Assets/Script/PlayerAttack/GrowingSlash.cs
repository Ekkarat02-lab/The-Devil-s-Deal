using System.Collections.Generic;
using Script.Enemy;
using Script.World;
using UnityEngine;

namespace Script.PlayerAttack
{
    // Skill 3: a slash wave that grows while flying forward and passes through enemies.
    // It hits each enemy it overlaps every tickInterval, and every hit on the same enemy hits harder:
    // x2, x4, x6, x8 (then stays at x8). Bosses always take x2: two waves used to skip half the fight.
    // Added at runtime by Attack onto a copy of the normal HitArea prefab.
    public class GrowingSlash : MonoBehaviour
    {
        public float minDamage;
        public float maxDamage;
        public float speed = 8f;
        public float lifetime = 1.2f;
        public float endScale = 3f;
        public float tickInterval = 0.25f;
        public float multiplierStep = 2f;
        public float maxMultiplier = 8f;
        public float bossMaxMultiplier = 2f;

        private readonly Dictionary<EnemyRecieveDamage, int> hitCounts = new Dictionary<EnemyRecieveDamage, int>();
        private readonly Dictionary<EnemyRecieveDamage, float> nextHitTimes = new Dictionary<EnemyRecieveDamage, float>();
        private Vector3 startScale;
        private float startTime;

        private void Start()
        {
            startScale = transform.localScale;
            startTime = Time.time;

            // Stay callbacks stop when both bodies sleep; a slash that keeps hitting must stay awake.
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null) body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        private void Update()
        {
            float progress = (Time.time - startTime) / lifetime;
            if (progress >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            transform.localScale = startScale * Mathf.Lerp(1f, endScale, progress);
            // Local right = the way the player faced (the copy keeps the player's rotation).
            transform.Translate(Vector2.right * speed * Time.deltaTime);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            EnemyRecieveDamage enemy = other.GetComponentInParent<EnemyRecieveDamage>();
            if (enemy == null)
            {
                return;
            }

            // Per enemy, not per collider: body + hitBox children must not double the ticks.
            if (nextHitTimes.TryGetValue(enemy, out float nextHitTime) && Time.time < nextHitTime)
            {
                return;
            }

            hitCounts.TryGetValue(enemy, out int hits);
            hits++;
            hitCounts[enemy] = hits;
            nextHitTimes[enemy] = Time.time + tickInterval;

            float multiplier = Mathf.Min(hits * multiplierStep, enemy.GetComponent<Boss>() != null ? bossMaxMultiplier : maxMultiplier);
            enemy.DealDamage(Random.Range(minDamage, maxDamage) * multiplier, multiplier >= 4f);
            Script.player.CameraFollow.Shake(0.1f, 0.05f * Mathf.Min(hits, 4));
        }
    }
}
