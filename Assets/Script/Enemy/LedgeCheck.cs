using UnityEngine;

// Shared by MonsterMovement and AIBase so walking enemies stop/turn at platform edges instead of walking off.
public static class LedgeCheck
{
    // Default ground for enemies: Default, Ground, OneWayPlatform layers.
    public static readonly LayerMask DefaultGround = (1 << 0) | (1 << 10) | (1 << 11);

    private const float LookAhead = 0.2f;
    private const float RayLength = 0.6f;
    private const float FeetInset = 0.05f;
    private static readonly RaycastHit2D[] hits = new RaycastHit2D[1];

    // True only when standing on ground with none just ahead; an airborne enemy is never "at a ledge".
    public static bool AtLedge(Collider2D body, float directionX, LayerMask ground)
    {
        if (body == null || Mathf.Approximately(directionX, 0f))
        {
            return false;
        }

        // Triggers (Checkpoint, scene exits, pickups) are not ground.
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(ground);

        Bounds bounds = body.bounds;
        float feetY = bounds.min.y + FeetInset;
        Vector2 below = new Vector2(bounds.center.x, feetY);
        Vector2 ahead = new Vector2(bounds.center.x + Mathf.Sign(directionX) * (bounds.extents.x + LookAhead), feetY);

        return Physics2D.Raycast(below, Vector2.down, filter, hits, RayLength) > 0
            && Physics2D.Raycast(ahead, Vector2.down, filter, hits, RayLength) == 0;
    }
}
