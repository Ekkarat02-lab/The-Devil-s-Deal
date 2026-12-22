using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A sword hanging under the ceiling. When the player walks under it, it shakes for a moment, drops to the floor,
    // sticks there briefly and winds back up. Only the falling blade hurts (the "Enemy" tag: the player's own hit,
    // blink and knock-back). Running through without stopping beats it.
    public class FallingSwordTrap : MonoBehaviour
    {
        [SerializeField] private float drop = 6f;       // from where it hangs down to the floor
        [SerializeField] private float warning = 0.6f; // a running player is past by then
        [SerializeField] private float fallSpeed = 32f;
        [SerializeField] private float riseSpeed = 4f;
        [SerializeField] private AudioClip fallSound, landSound;

        private Transform blade;
        private Collider2D edge;
        private Vector3 top;
        private float timer;
        private enum State { Hanging, Shaking, Falling, Stuck, Rising }
        private State state;

        private void Awake()
        {
            blade = transform.GetChild(0);
            edge = blade.GetComponent<Collider2D>();
            top = blade.localPosition;
            edge.enabled = false;
        }

        private void Update()
        {
            switch (state)
            {
                case State.Hanging:
                    if (PlayerUnder()) { state = State.Shaking; timer = warning; }
                    break;
                case State.Shaking:
                    blade.localPosition = top + new Vector3(Mathf.Sin(Time.time * 70f) * 0.08f, 0f, 0f);
                    if ((timer -= Time.deltaTime) > 0f) break;
                    blade.localPosition = top;
                    state = State.Falling;
                    edge.enabled = true;
                    Play(fallSound, 0.5f);
                    break;
                case State.Falling:
                    Vector3 bottom = top + Vector3.down * drop;
                    blade.localPosition = Vector3.MoveTowards(blade.localPosition, bottom, fallSpeed * Time.deltaTime);
                    if (blade.localPosition != bottom) break; // == is approximate: a float < test could miss forever
                    state = State.Stuck;
                    timer = 0.8f;
                    edge.enabled = false; // stuck in the floor: harmless, the player can pass it
                    Play(landSound, 0.4f);
                    break;
                case State.Stuck:
                    if ((timer -= Time.deltaTime) <= 0f) state = State.Rising;
                    break;
                case State.Rising:
                    blade.localPosition = Vector3.MoveTowards(blade.localPosition, top, riseSpeed * Time.deltaTime);
                    if (blade.localPosition == top) { state = State.Hanging; timer = 0.6f; }
                    break;
            }
        }

        private bool PlayerUnder()
        {
            if (PlayerHealth.instance == null || PlayerHealth.instance.IsDead || Cutscene.Playing) return false;
            Vector2 p = PlayerHealth.instance.transform.position, at = transform.position;
            return Mathf.Abs(p.x - at.x) < 1.6f && p.y < at.y && p.y > at.y - drop - 3f;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null && PlayerHealth.instance != null && Vector2.Distance(PlayerHealth.instance.transform.position, transform.position) < 16f)
                AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : transform.position, volume);
        }
    }
}
