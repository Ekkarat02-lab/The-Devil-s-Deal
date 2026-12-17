using Script.ManagerGame;
using UnityEngine;

namespace Script.World
{
    // Where the player begins a scene: move this object, its position is where the feet go. A reached checkpoint comes first.
    // A scene without one starts where the Player object stands.
    public class PlayerStart : MonoBehaviour
    {
        public static void Place(Transform player)
        {
            PlayerStart start = FindAnyObjectByType<PlayerStart>();
            if (start == null) return;

            // From the pivot down to the feet, plus a little so it never starts inside the floor.
            BoxCollider2D body = player.GetComponent<BoxCollider2D>();
            float feet = (body.offset.y - body.size.y / 2f) * player.lossyScale.y;
            Checkpoint.Place(player, start.transform.position + Vector3.up * (0.1f - feet));
        }

        // The player's size, standing on the point.
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1.7f, new Vector3(1f, 3.4f));
            Gizmos.DrawSphere(transform.position, 0.3f);
        }
    }
}
