using System.Collections.Generic;
using Script.ManagerGame;
using UnityEngine;

namespace Script.World
{
    // One room of a connected map: while the player is inside, CameraFollow never shows anything beyond it.
    // Centre = this object's position. Levels without any CameraRoom keep the free camera.
    public class CameraRoom : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(40f, 20f);

        private static readonly List<CameraRoom> rooms = new List<CameraRoom>();
        private static CameraRoom current;

        private string id;

        public static IReadOnlyList<CameraRoom> All => rooms;
        public static CameraRoom Current => current;

        // Been in during this run: kept with the gates and broken walls, so respawns and World_1's save remember it.
        public bool Visited => Checkpoint.WasKilled(id);

        public Rect Area => new Rect((Vector2)transform.position - size / 2f, size);

        // Enemies stop this far from a doorway to the next room: a hit there knocked the player back through it, and
        // the view flipped between the two rooms.
        private const float DoorMargin = 6f; // a hit throws the player about 4
        private readonly List<Rect> doors = new List<Rect>(); // openings in my right-hand side: x = the line between the rooms, no width

        private void Start()
        {
            foreach (CameraRoom other in rooms)
            {
                Rect a = Area, b = other.Area;
                if (other == this || Mathf.Abs(a.xMax - b.xMin) > 3f) continue; // not next to my right-hand side
                float x = (a.xMax + b.xMin) / 2f, low = float.NaN, high = 0f;
                for (float y = Mathf.Max(a.yMin, b.yMin) + 0.5f; y < Mathf.Min(a.yMax, b.yMax); y += 0.5f)
                {
                    if (Rock(new Vector2(x, y)) || Rock(new Vector2(x - 1.5f, y)) || Rock(new Vector2(x + 1.5f, y))) continue;
                    if (float.IsNaN(low)) low = y;
                    high = y;
                }
                if (!float.IsNaN(low)) doors.Add(Rect.MinMaxRect(x, low, x, high));
            }
        }

        // Only the tiles: a shut gate or a breakable wall in the doorway is still a doorway.
        private static bool Rock(Vector2 point)
        {
            foreach (Collider2D found in Physics2D.OverlapPointAll(point))
                if (found is UnityEngine.Tilemaps.TilemapCollider2D || found is CompositeCollider2D) return true;
            return false;
        }

        // Would going this way from here take an enemy up to a doorway? reach: how far one move carries it (a hop).
        public static bool DoorAhead(Vector2 from, float directionX, float reach = 0f)
        {
            foreach (CameraRoom room in rooms)
                foreach (Rect door in room.doors)
                    if (from.y > door.yMin - 2f && from.y < door.yMax + 2f && (door.x - from.x) * directionX > 0f &&
                        Mathf.Abs(door.x - from.x) < DoorMargin + reach) return true;
            return false;
        }

        private void Awake() => id = Checkpoint.SceneObjectId(gameObject);
        private void OnEnable() => rooms.Add(this);
        private void OnDisable() => rooms.Remove(this);

        // Where the camera should be to look at this position without leaving the room.
        public static Vector3 Clamp(Vector3 position, Vector2 cameraHalfSize)
        {
            if (current == null || !current.Area.Contains(position))
            {
                // In a doorway between two rooms: keep the last one.
                foreach (CameraRoom room in rooms)
                {
                    if (room.Area.Contains(position))
                    {
                        current = room;
                        Checkpoint.RecordKill(room.id);
                        break;
                    }
                }
            }

            if (current == null)
            {
                return position;
            }

            Rect area = current.Area;
            position.x = ClampAxis(position.x, area.xMin, area.xMax, cameraHalfSize.x);
            position.y = ClampAxis(position.y, area.yMin, area.yMax, cameraHalfSize.y);
            return position;
        }

        // A room smaller than the screen is centred.
        private static float ClampAxis(float value, float min, float max, float half) =>
            max - min <= 2f * half ? (min + max) / 2f : Mathf.Clamp(value, min + half, max - half);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
