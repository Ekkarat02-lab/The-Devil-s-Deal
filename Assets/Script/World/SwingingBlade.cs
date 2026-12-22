using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A blade on a chain, hung from the ceiling, swinging like a pendulum. Its lowest point is at head height, so the
    // way past is to go under while it is out at one side. The blade hurts like an enemy (the "Enemy" tag).
    public class SwingingBlade : MonoBehaviour
    {
        [SerializeField] private float swing = 65f;   // degrees each side
        [SerializeField] private float period = 2.6f; // seconds for a whole swing there and back
        [SerializeField] private float offset;
        [SerializeField] private AudioClip sound;

        private float lastSide;

        private void Update()
        {
            float phase = (Time.time + offset) / period * Mathf.PI * 2f;
            transform.localRotation = Quaternion.Euler(0f, 0f, swing * Mathf.Sin(phase));
            float side = Mathf.Sign(Mathf.Sin(phase));
            if (side != lastSide && sound != null && PlayerHealth.instance != null &&
                Vector2.Distance(PlayerHealth.instance.transform.position, transform.position) < 14f)
                AudioSource.PlayClipAtPoint(sound, Camera.main != null ? Camera.main.transform.position : transform.position, 0.3f);
            lastSide = side; // a whoosh each time it passes the bottom
        }
    }
}
