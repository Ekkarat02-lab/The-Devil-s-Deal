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

        // Walking into another room, like Hollow Knight: the screen goes black, the camera jumps to the new room,
        // the picture comes back. Without it the camera swept across the wall between the two.
        private const float FadeOut = 0.12f, FadeIn = 0.28f;
        private Script.World.CameraRoom room;
        private float changedAt = -1f; // unscaled: the pause menu stops Time.time
        private bool jumped;
        private UnityEngine.UI.Image black;

        // False while the screen darkens over the room just left; true again once the camera has jumped to the new one.
        public static bool ShowsCurrentRoom => current == null || current.changedAt < 0f || current.jumped;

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

                Script.World.CameraRoom now = Script.World.CameraRoom.Current;
                if (now != room)
                {
                    if (room != null && changedAt < 0f) { changedAt = Time.unscaledTime; jumped = false; } // not at the scene's start, not twice on a doorstep
                    room = now;
                }
                float since = changedAt < 0f ? -1f : Time.unscaledTime - changedAt;
                if (since >= FadeOut && !jumped)
                {
                    // The jump's frame is fully black, however late it comes: a slow frame showed the cut half lit.
                    changedAt = Time.unscaledTime - FadeOut; since = FadeOut; jumped = true;
                    transform.position = destination; velocity = Vector3.zero;
                }
                else if (since >= FadeOut + FadeIn) { changedAt = -1f; since = -1f; }
                SetBlack(since < 0f ? 0f : since < FadeOut ? since / FadeOut : 1f - (since - FadeOut) / FadeIn);

                // While it darkens the camera stays on the old room.
                if (since < 0f || since > FadeOut) transform.position = Vector3.SmoothDamp(transform.position, destination, ref velocity, dampTime);
            }

            followPosition = transform.position;

            // Paused, Time.time stands still: a shake caught by the pause would never end.
            if (Time.time < shakeEndTime && Time.timeScale > 0f)
            {
                transform.position += (Vector3)(Random.insideUnitCircle * shakeMagnitude);
            }
        }

        // Under the HUD (its canvases are order 0 and up), over the world.
        private void SetBlack(float alpha)
        {
            if (black == null)
            {
                if (alpha <= 0f) return;
                Canvas canvas = new GameObject("Room Fade").AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -10;
                RectTransform whole = Script.ManagerGame.RuntimeUI.CreateRect("Black", canvas.transform, Vector2.zero, Vector2.zero);
                Script.ManagerGame.RuntimeUI.Stretch(whole);
                black = whole.gameObject.AddComponent<UnityEngine.UI.Image>();
                black.raycastTarget = false;
            }
            black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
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
