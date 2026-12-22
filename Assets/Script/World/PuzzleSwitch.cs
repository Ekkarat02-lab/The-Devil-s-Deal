using System.Collections.Generic;
using UnityEngine;

namespace Script.World
{
    // Something in a puzzle the sword strikes: a torch, a rune stone, a lever. It only tells its PuzzleLock;
    // the lock decides what that means and lights it (Show).
    public class PuzzleSwitch : MonoBehaviour
    {
        private const float Reach = 3.5f; // as far as BreakableWall: one swing's reach

        [SerializeField] private PuzzleLock owner;
        [Tooltip("Its colour when lit; dim when not")]
        [SerializeField] private Color color = Color.white;

        private static readonly List<PuzzleSwitch> switches = new List<PuzzleSwitch>();

        private SpriteRenderer look;
        private Collider2D body;
        private float readyAt;

        public Color Color => color;

        private void Awake()
        {
            look = GetComponentInChildren<SpriteRenderer>();
            body = GetComponent<Collider2D>();
            Show(false);
        }

        private void OnEnable() => switches.Add(this);
        private void OnDisable() => switches.Remove(this);

        // Attack, on every slash: every switch in front of the player within a swing's reach.
        public static void Struck(Vector2 player, float facing)
        {
            for (int i = switches.Count - 1; i >= 0; i--)
            {
                PuzzleSwitch hit = switches[i];
                Vector2 near = hit.body != null ? hit.body.ClosestPoint(player) : (Vector2)hit.transform.position;
                if (Vector2.Distance(near, player) > Reach || (near.x - player.x) * facing < -0.5f || Time.time < hit.readyAt) continue;
                hit.readyAt = Time.time + 0.3f; // one swing, one press
                Script.Enemy.EnemyFx.Burst(hit.look, near, hit.color, 12, 4f, 0.4f, 2f);
                hit.owner.Press(hit);
            }
        }

        public void Show(bool lit) => look.color = lit ? color : Color.Lerp(color, new Color(0.2f, 0.2f, 0.22f), 0.7f);

        // A wrong press: red for a moment.
        public void Flash(Color flash) => look.color = flash;
    }
}
