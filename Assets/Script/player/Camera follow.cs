using UnityEngine;

namespace Script.player
{
    public class CameraFollow : MonoBehaviour
    {
        public float dampTime = 0.15f;
        public Vector3 velocity = Vector3.zero;
        public Transform target;
        public new Camera camera;

        private static CameraFollow current;
        private Vector3 followPosition;
        private float shakeEndTime;
        private float shakeMagnitude;

        private void Start()
        {
            camera = GetComponent<Camera>();
            // Start, not Awake: Checkpoint.MoveToSaved snaps the camera during the player's Awake.
            followPosition = target ? KeepInRoom(transform.position) : transform.position;
            current = this;
        }

        private static float hitStopUntil;

        // Near-freeze for a few hundredths of a second when a hit lands, which gives it weight.
        // Not 0: the pause menu takes timeScale 0 as another screen having stopped the game and would ignore Esc.
        // With a higher scale it is slow motion (a boss's death). A shorter one never cuts a longer one off.
        public static void HitStop(float seconds, float scale = 0.05f)
        {
            if (current == null || Script.ManagerGame.PauseMenu.IsPaused || Time.unscaledTime + seconds < hitStopUntil) return;
            hitStopUntil = Time.unscaledTime + seconds;
            Time.timeScale = scale;
        }

        private void Update()
        {
            if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil)
            {
                hitStopUntil = 0f;
                if (!Script.ManagerGame.PauseMenu.IsPaused) Time.timeScale = 1f;
            }

            // Follow from the un-shaken position so the shake never drags the camera off target.
            transform.position = followPosition;

            if (target)
            {
                Vector3 point = camera.WorldToViewportPoint(target.position);
                Vector3 delta = target.position - camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, point.z));
                Vector3 destination = KeepInRoom(transform.position + delta);
                transform.position = Vector3.SmoothDamp(transform.position, destination, ref velocity, dampTime);
            }

            followPosition = transform.position;

            // Paused, Time.time stands still: a shake caught by the pause would never end.
            if (Time.time < shakeEndTime && Time.timeScale > 0f)
            {
                transform.position += (Vector3)(Random.insideUnitCircle * shakeMagnitude);
            }
        }

        private Vector3 KeepInRoom(Vector3 position) =>
            Script.World.CameraRoom.Clamp(position, new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize));

        // Called on hits, e.g. CameraFollow.Shake(0.1f, 0.1f); a stronger shake already running is kept.
        public static void Shake(float duration, float magnitude)
        {
            if (current == null)
            {
                return;
            }

            if (Time.time >= current.shakeEndTime || magnitude >= current.shakeMagnitude)
            {
                current.shakeMagnitude = magnitude;
            }

            current.shakeEndTime = Mathf.Max(current.shakeEndTime, Time.time + duration);
        }
    }
}
