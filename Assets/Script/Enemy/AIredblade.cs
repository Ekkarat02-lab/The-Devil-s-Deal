using UnityEngine;

public class AIredblade : AIBase
{
    protected override void SpawnProjectile()
    {
        if (bulletPrefab == null || player == null)
        {
            return;
        }

        Vector2 direction = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Instantiate(bulletPrefab, transform.position, Quaternion.Euler(0f, 0f, angle));
    }
}
