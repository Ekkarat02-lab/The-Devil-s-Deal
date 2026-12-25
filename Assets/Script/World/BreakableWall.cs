using System.Collections;
using System.Collections.Generic;
using Script.ManagerGame;
using UnityEngine;

namespace Script.World
{
    // A wall that looks like the room's edge and hides a nook behind it (the veil). Three slashes break it, for good.
    public class BreakableWall : MonoBehaviour
    {
        private const int HitsToBreak = 3;
        private const float Reach = 3.5f; // EnemyBrain.SwingReach

        private static readonly List<BreakableWall> walls = new List<BreakableWall>();

        [SerializeField] private GameObject veil;

        private string id;
        private int hits;
        private Collider2D body;

        private void Awake()
        {
            body = GetComponent<Collider2D>();
            id = Checkpoint.SceneObjectId(gameObject);
            if (!Checkpoint.WasKilled(id)) return;
            veil.SetActive(false);
            gameObject.SetActive(false);
        }

        private void OnEnable() => walls.Add(this);
        private void OnDisable() => walls.Remove(this);

        // Attack, on every slash.
        public static void Struck(Vector2 player, float facing)
        {
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                BreakableWall wall = walls[i];
                Vector2 near = wall.body.ClosestPoint(player);
                if (Vector2.Distance(near, player) > Reach || (near.x - player.x) * facing < -0.5f) continue;
                wall.Hit(near);
            }
        }

        private void Hit(Vector2 at)
        {
            hits++;
            Script.Enemy.EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), at, Script.Enemy.EnemyFx.Dust, 10, 5f, 0.5f, 6f);
            Script.player.CameraFollow.Shake(0.15f, 0.15f);
            if (hits < HitsToBreak)
            {
                StartCoroutine(Jolt());
                return;
            }

            Checkpoint.RecordKill(id);
            WorldSave.Save();
            Script.Enemy.EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), body.bounds.center, Script.Enemy.EnemyFx.Dust, 40, 7f, 0.9f, 8f);
            SpriteFx.Play(SpriteFx.Kind.Explosion, body.bounds.center, Mathf.Clamp(body.bounds.size.y, 3f, 7f), GetComponentInChildren<SpriteRenderer>());
            Script.player.CameraFollow.Shake(0.35f, 0.3f);
            body.enabled = false;
            foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>()) part.enabled = false;
            veil.AddComponent<VeilFade>();
            enabled = false; // out of the list
        }

        private IEnumerator Jolt()
        {
            Vector3 home = transform.position;
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                transform.position = home + (Vector3)Random.insideUnitCircle * 0.08f;
                yield return null;
            }
            transform.position = home;
        }

        private class VeilFade : MonoBehaviour
        {
            private IEnumerator Start()
            {
                SpriteRenderer[] parts = GetComponentsInChildren<SpriteRenderer>();
                for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                {
                    foreach (SpriteRenderer part in parts) part.color = new Color(part.color.r, part.color.g, part.color.b, 1f - t / 0.8f);
                    yield return null;
                }
                gameObject.SetActive(false);
            }
        }
    }
}
