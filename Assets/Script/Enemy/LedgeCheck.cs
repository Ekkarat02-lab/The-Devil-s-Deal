using System.Collections.Generic;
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

    private const float WallNormal = 0.9f; // steeper than the rounded floor seams enemies slide over
    private const float WallMinHeight = 0.3f; // a seam between two floor tiles can also push straight sideways, at the feet
    private static readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>();

    // True when a patrol can't go on this way: a ledge, or a wall or another enemy it is already pressed against.
    public static bool Blocked(Collider2D body, float directionX, LayerMask ground)
    {
        if (AtLedge(body, directionX, ground))
        {
            return true;
        }

        if (body == null || body.attachedRigidbody == null)
        {
            return false;
        }

        if (Script.World.SafeZone.Blocks(body.bounds, directionX)) return true;
        // Bosses charge the whole arena, whose doors are shut during the fight.
        if (Script.World.CameraRoom.DoorAhead(body.bounds.center, directionX) && !body.TryGetComponent(out Script.World.Boss _)) return true;

        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(ground | 1 << 7); // Enemies: two that met kept pushing each other for good
        body.attachedRigidbody.GetContacts(filter, contacts);
        foreach (ContactPoint2D contact in contacts)
        {
            if (Mathf.Abs(contact.normal.x) > WallNormal && contact.point.y > body.bounds.min.y + WallMinHeight && (contact.point.x - body.bounds.center.x) * directionX > 0f)
            {
                return true;
            }
        }
        return false;
    }
}
