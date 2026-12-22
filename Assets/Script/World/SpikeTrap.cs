using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A strip of floor spikes that comes up on a beat: hidden, tips peeking (the warning), up and hurting, down again.
    // Traps side by side can be put out of step with offset. Hurts like an enemy (the "Enemy" tag).
    public class SpikeTrap : MonoBehaviour
    {
        [SerializeField] private float down = 1.6f, warn = 0.5f, up = 1.1f;
        [SerializeField] private float offset;
        [SerializeField] private AudioClip sound;

        private SpriteRenderer look;
        private Collider2D edge;
        private float width;
        private bool wasUp;

        private void Awake()
        {
            look = GetComponentInChildren<SpriteRenderer>();
            edge = GetComponent<Collider2D>();
            width = ((BoxCollider2D)edge).size.x;
            look.sprite = Spikes.Art();
            look.drawMode = SpriteDrawMode.Tiled; // after the sprite: setting one resets the size
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.time + offset, down + warn + up);
            float height = t < down ? 0f : t < down + warn ? 0.3f : 1f;
            bool isUp = height >= 1f;
            if (isUp && !wasUp && sound != null && PlayerHealth.instance != null &&
                Vector2.Distance(PlayerHealth.instance.transform.position, transform.position) < 14f)
                AudioSource.PlayClipAtPoint(sound, Camera.main != null ? Camera.main.transform.position : transform.position, 0.35f);
            wasUp = isUp;
            edge.enabled = isUp;
            look.enabled = height > 0f;
            look.size = new Vector2(width, Mathf.Max(0.01f, height));
            look.transform.localPosition = new Vector3(0f, height / 2f, 0f);
        }
    }
}
