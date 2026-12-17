using Script.Enemy;
using UnityEngine;

namespace Script.PlayerAttack
{
    public class TestProjectile : MonoBehaviour
    {
        public float damage;
        public System.Action OnHit; // the down slash's bounce
        private bool hasHit;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            // InParent: hits on child colliders (Devil "hitBox", redblade "Damge") must reach the root's health.
            EnemyRecieveDamage enemy = collision.GetComponentInParent<EnemyRecieveDamage>();

            // Only an enemy uses up the slash: touching the ground, a checkpoint or a potion first used to
            // destroy it without dealing any damage.
            // Destroy is deferred: hitting body + hitBox in the same step used to deal damage twice.
            if (hasHit || enemy == null || enemy.IsDodging)
            {
                return;
            }

            hasHit = true;
            enemy.DealDamage(damage);
            if (Script.Player.PlayerFocus.Instance != null) Script.Player.PlayerFocus.Instance.GainFromHit();
            OnHit?.Invoke();
            Script.player.CameraFollow.Shake(0.1f, 0.08f);
            Destroy(gameObject);
        }
    }
}
