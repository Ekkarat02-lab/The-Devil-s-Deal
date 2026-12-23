using UnityEngine;

namespace Script.Enemy
{
    // Is there anything solid in the way? The player is on the Default layer like some walls, so they are told apart here.
    public static class EnemySight
    {
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[4];

        public static bool Sees(Vector2 from, Collider2D target, float radius)
        {
            if (target == null || !target.gameObject.activeInHierarchy || Script.World.Cutscene.Playing || Script.World.SafeZone.PlayerInside) return false;
            Vector2 to = (Vector2)target.bounds.center - from;
            return to.magnitude <= radius && !Blocked(from, to, to.magnitude, target);
        }

        public static bool Blocked(Vector2 from, Vector2 direction, float distance, Collider2D target)
        {
            ContactFilter2D walls = new ContactFilter2D { useTriggers = false };
            walls.SetLayerMask(LedgeCheck.DefaultGround);
            int count = Physics2D.Raycast(from, direction, walls, hits, distance);
            for (int i = 0; i < count; i++) if (hits[i].collider != target) return true;
            return false;
        }
    }
}
