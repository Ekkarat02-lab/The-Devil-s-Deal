using UnityEngine;

public class AIredblade : AIBase
{
    protected override void SpawnProjectile()
    {
        if (bulletPrefab == null || player == null)
        {
            return;
        }

        // From the front edge (sword tip included): from the centre the short-lived slash (0.15 s) used up its
        // flight inside redblade's own body and faded before it reached a player standing at stopDistance.
        Bounds bounds = SolidBounds();
        Vector2 origin = new Vector2(bounds.center.x + Mathf.Sign(player.position.x - transform.position.x) * bounds.extents.x,
            transform.position.y);

        Vector2 direction = ((Vector2)player.position - origin).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Instantiate(bulletPrefab, origin, Quaternion.Euler(0f, 0f, angle));
        Script.Enemy.EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), origin, new Color(1f, 0.3f, 0.25f), 10, 5f, 0.25f);
    }
}
