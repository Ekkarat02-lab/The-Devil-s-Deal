using UnityEngine;

public class AIenemy : AIBase
{
    public Transform firePoint;

    protected override void SpawnProjectile()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            return;
        }

        Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
    }
}
