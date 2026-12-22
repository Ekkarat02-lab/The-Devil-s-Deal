using System.Collections;
using UnityEngine;

namespace Script.World
{
    // A stone barrier of a puzzle (a column of blocks, or a row: a hatch in the floor). Opening fades it out and lets
    // the player through; PuzzleLock and PressurePlate open and close it. Shut when the scene loads.
    [RequireComponent(typeof(Collider2D))]
    public class PuzzleDoor : MonoBehaviour
    {
        private Collider2D body;
        private SpriteRenderer[] looks;
        private Coroutine fading;
        private bool open;

        public bool IsOpen => open;

        private void Init()
        {
            if (body != null) return;
            body = GetComponent<Collider2D>();
            looks = GetComponentsInChildren<SpriteRenderer>();
        }

        // instant: when the scene loads with the puzzle already solved.
        public void SetOpen(bool value, bool instant = false)
        {
            Init();
            if (open == value && !instant) return;
            open = value;
            body.enabled = !value;
            if (fading != null) StopCoroutine(fading);
            if (instant || !isActiveAndEnabled) SetAlpha(value ? 0f : 1f);
            else
            {
                fading = StartCoroutine(Fade(value ? 0f : 1f));
                Script.player.CameraFollow.Shake(0.12f, 0.25f);
                if (looks.Length > 0) Script.Enemy.EnemyFx.Burst(looks[0], body.bounds.center, Script.Enemy.EnemyFx.Dust, 20, 5f, 0.6f, 4f);
            }
        }

        private IEnumerator Fade(float to)
        {
            float from = looks.Length > 0 ? looks[0].color.a : to;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, t / 0.4f));
                yield return null;
            }
            SetAlpha(to);
        }

        private void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer look in looks)
            {
                Color c = look.color;
                c.a = alpha;
                look.color = c;
            }
        }
    }
}
