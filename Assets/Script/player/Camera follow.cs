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
            followPosition = transform.position;
            current = this;
        }

        private void Update()
        {
            // Follow from the un-shaken position so the shake never drags the camera off target.
            transform.position = followPosition;

            if (target)
            {
                Vector3 point = camera.WorldToViewportPoint(target.position);
                Vector3 delta = target.position - camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, point.z));
                Vector3 destination = transform.position + delta;
                transform.position = Vector3.SmoothDamp(transform.position, destination, ref velocity, dampTime);
            }

            followPosition = transform.position;

            if (Time.time < shakeEndTime)
            {
                transform.position += (Vector3)(Random.insideUnitCircle * shakeMagnitude);
            }
        }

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
