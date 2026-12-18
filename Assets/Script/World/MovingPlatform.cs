using UnityEngine;

namespace Script.World
{
    // Goes back and forth between its start and start + travel, pausing at each end, and carries the player standing on it.
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector2 travel = new Vector2(6f, 0f);
        [SerializeField] private float speed = 3f;
        [SerializeField] private float pause = 0.8f;

        private Rigidbody2D body;
        private Collider2D top;
        private Vector2 from;
        private float clock;
        private Rigidbody2D rider;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            top = GetComponent<Collider2D>();
            from = body.position;
        }

        private void OnEnable() => Hazards.Add(GetComponent<Collider2D>());
        private void OnDisable() => Hazards.Remove(GetComponent<Collider2D>());

        private void FixedUpdate()
        {
            float move = travel.magnitude / speed;
            clock = (clock + Time.fixedDeltaTime) % (2f * (move + pause));
            float t = clock < move ? clock / move : clock < move + pause ? 1f : clock < 2f * move + pause ? 1f - (clock - move - pause) / move : 0f;
            Vector2 next = from + travel * Mathf.SmoothStep(0f, 1f, t);
            Vector2 step = next - body.position;
            body.MovePosition(next);
            if (rider != null) rider.position += step;
            rider = null; // set again by OnCollisionStay2D while still standing here
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!collision.collider.CompareTag("Player")) return;
            if (collision.collider.bounds.min.y >= top.bounds.max.y - 0.2f) rider = collision.rigidbody;
        }
    }
}
