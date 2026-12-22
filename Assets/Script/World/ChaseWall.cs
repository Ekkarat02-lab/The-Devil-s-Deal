using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A wall of hellfire that comes after the player once they step into its start zone (this object's trigger) and
    // sweeps `travel` at `speed`. Caught: hurt and put back at the start, where it waits again. Once `until` is
    // solved (the lever at the far end) it never comes back.
    [RequireComponent(typeof(BoxCollider2D))]
    public class ChaseWall : MonoBehaviour
    {
        [SerializeField] private Transform wall;
        [SerializeField] private Vector2 travel = new Vector2(90f, 0f);
        [SerializeField] private float speed = 13f; // the player runs at 15: a clean run stays ahead, a stumble or two does not
        [SerializeField] private int damage = 30;
        [SerializeField] private PuzzleLock until;

        private static readonly Color Flame = new Color(1f, 0.45f, 0.1f);

        private Vector3 home;
        private Collider2D fire;
        private SpriteRenderer look;
        private bool running;
        private float gone;
        private float nextSpark;

        public bool Running => running;

        private void Awake()
        {
            home = wall.position;
            fire = wall.GetComponent<Collider2D>();
            look = wall.GetComponentInChildren<SpriteRenderer>();
            wall.gameObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (running || !other.CompareTag("Player") || (until != null && until.Solved)) return;
            running = true;
            gone = 0f;
            wall.position = home;
            wall.gameObject.SetActive(true);
            if (other.TryGetComponent(out PlayerHUD hud)) hud.ShowMessage("RUN!\n<size=55%>The fire is coming</size>", 2f);
        }

        private void Update()
        {
            if (!running) return;

            gone += speed * Time.deltaTime;
            wall.position = home + (Vector3)(travel.normalized * Mathf.Min(gone, travel.magnitude));
            if (Time.time >= nextSpark)
            {
                nextSpark = Time.time + 0.07f;
                Script.Enemy.EnemyFx.Burst(look, (Vector2)wall.position + new Vector2(1.5f, Random.Range(-fire.bounds.extents.y, fire.bounds.extents.y)), Flame, 5, 4f, 0.5f, -1f);
            }

            PlayerHealth player = PlayerHealth.instance;
            if (player != null && player.CurrentHealth > 0 && fire.bounds.Contains(new Vector3(player.transform.position.x, player.transform.position.y, fire.bounds.center.z)))
            {
                Stop();
                player.TakeFallDamage(damage);
                // Back to the start: stepping into the zone again sets the fire off again.
                if (player.CurrentHealth > 0) Checkpoint.Place(player.transform, transform.position + Vector3.left * 4f);
            }
            else if (gone >= travel.magnitude + 2f || (until != null && until.Solved)) Stop();
        }

        private void Stop()
        {
            running = false;
            wall.gameObject.SetActive(false);
        }
    }
}
