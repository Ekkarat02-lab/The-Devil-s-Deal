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
