using System.Collections;
using UnityEngine;

namespace Script.World
{
    // Shakes when stood on, falls apart, and comes back a few seconds later.
    public class CrumblePlatform : MonoBehaviour
    {
        private const float ShakeTime = 0.55f;
        private const float GoneTime = 2.5f;

        private Collider2D top;
        private SpriteRenderer[] parts;
        private bool crumbling;

        private void Awake()
        {
            top = GetComponent<Collider2D>();
            parts = GetComponentsInChildren<SpriteRenderer>();
        }

        private void OnEnable() => Hazards.Add(GetComponent<Collider2D>());
        private void OnDisable() => Hazards.Remove(GetComponent<Collider2D>());

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (crumbling || !collision.collider.CompareTag("Player")) return;
            if (collision.collider.bounds.min.y >= top.bounds.max.y - 0.2f) StartCoroutine(Crumble());
        }

        private bool PlayerInside()
        {
            foreach (Collider2D inside in Physics2D.OverlapBoxAll(top.bounds.center, top.bounds.size, 0f))
                if (inside.CompareTag("Player")) return true;
            return false;
        }

        private IEnumerator Crumble()
        {
            crumbling = true;
            Vector3[] homes = new Vector3[parts.Length];
            for (int i = 0; i < parts.Length; i++) homes[i] = parts[i].transform.localPosition;
            for (float t = 0f; t < ShakeTime; t += Time.deltaTime)
            {
                for (int i = 0; i < parts.Length; i++) parts[i].transform.localPosition = homes[i] + (Vector3)Random.insideUnitCircle * 0.07f;
                yield return null;
            }
            for (int i = 0; i < parts.Length; i++) parts[i].transform.localPosition = homes[i];

            Script.Enemy.EnemyFx.Burst(parts[0], top.bounds.center, Script.Enemy.EnemyFx.Dust, 18, 3f, 0.7f, 10f);
            top.enabled = false;
            foreach (SpriteRenderer part in parts) part.enabled = false;
            yield return new WaitForSeconds(GoneTime);

            // Not back inside a player still falling through it.
            while (PlayerInside()) yield return new WaitForSeconds(0.2f);
            top.enabled = true;
            foreach (SpriteRenderer part in parts) part.enabled = true;
            crumbling = false;
        }
    }
}
