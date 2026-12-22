using UnityEngine;

namespace Script.World
{
    // A stone block the player shoves by walking into it (a heavy Rigidbody2D). It goes back where it started when it
    // leaves its area, or when the player leaves the room: a block pushed into a corner never locks a puzzle for good.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PushBlock : MonoBehaviour
    {
        [Tooltip("World rect the block must stay in; the player may walk anywhere in the room")]
        [SerializeField] private Rect area;

        private Rigidbody2D body;
        private Vector2 home;
        private float pushedAt;
        private CameraRoom room;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            home = body.position;
        }

        private void Start()
        {
            foreach (CameraRoom r in CameraRoom.All)
                if (r.Area.Contains(home)) room = r;
        }

        private void FixedUpdate()
        {
            // Stone doesn't slide: it stops as soon as the player stops pushing, so it can be set down on a plate.
            if (Time.time > pushedAt + 0.1f)
            {
                Vector2 v = body.linearVelocity;
                body.linearVelocity = new Vector2(Mathf.MoveTowards(v.x, 0f, 60f * Time.fixedDeltaTime), v.y);
            }
            Transform player = Script.Player.PlayerHealth.instance != null ? Script.Player.PlayerHealth.instance.transform : null;
            bool playerAway = player != null && !(room != null ? room.Area : area).Contains(player.position);
            if (area.Contains(body.position) && !(playerAway && body.position != home)) return;
            body.position = home;
            body.linearVelocity = Vector2.zero;
        }

        private void OnCollisionStay2D(Collision2D other)
        {
            if (other.collider.CompareTag("Player")) pushedAt = Time.time;
        }
    }
}
