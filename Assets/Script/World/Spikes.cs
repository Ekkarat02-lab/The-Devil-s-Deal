using System.Collections.Generic;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // Spikes and platforms: places the player is never sent back to (LostCoins keeps the last safe floor).
    public static class Hazards
    {
        private static readonly List<Collider2D> areas = new List<Collider2D>();

        public static void Add(Collider2D area) => areas.Add(area);
        public static void Remove(Collider2D area) => areas.Remove(area);

        public static bool IsUnsafe(Vector2 player)
        {
            foreach (Collider2D area in areas)
            {
                Bounds b = area.bounds;
                if (player.x > b.min.x - 1.5f && player.x < b.max.x + 1.5f && player.y > b.min.y - 1f && player.y < b.max.y + 4.5f) return true;
            }
            return false;
        }
    }

    // A row of spikes. Touching it hurts and puts the player back on the last safe floor.
    public class Spikes : MonoBehaviour
    {
        private const float Damage = 15f;
        private static Sprite art;
        private static float nextHurt; // one hit per fall: the Stay can fire again before the move back reaches physics

        private Collider2D area;

        private void Awake()
        {
            area = GetComponent<Collider2D>();
            SpriteRenderer look = GetComponentInChildren<SpriteRenderer>();
            look.sprite = Art();
            look.drawMode = SpriteDrawMode.Tiled; // after the sprite: setting one resets the size
            look.size = new Vector2(((BoxCollider2D)area).size.x + 0.2f, 1f);
        }

        private void OnEnable() => Hazards.Add(GetComponent<Collider2D>());
        private void OnDisable() => Hazards.Remove(GetComponent<Collider2D>());

        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time < nextHurt || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerHealth health) || health.CurrentHealth <= 0f) return;
            nextHurt = Time.time + 0.5f;
            health.TakeFallDamage(Damage);
            if (health.CurrentHealth <= 0f) return; // dying: PlayerHealth takes it from here
            Vector2 back = other.TryGetComponent(out LostCoins tracker) ? tracker.LastFloor : (Vector2)other.transform.position + Vector2.up * 6f;
            Rigidbody2D body = other.attachedRigidbody;
            body.position = back;
            other.transform.position = back;
            body.linearVelocity = Vector2.zero;
        }

        // Two grey teeth per unit, drawn here: the project has no spike art.
        internal static Sprite Art() // SpikeTrap draws the same teeth
        {
            if (art != null) return art;
            const int size = 16;
            Texture2D texture = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            Color clear = new Color(0, 0, 0, 0), edge = new Color(0.25f, 0.24f, 0.3f), body = new Color(0.72f, 0.72f, 0.8f), tip = new Color(0.95f, 0.95f, 1f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int local = x % 8;
                    float half = 3.5f * (1f - y / (float)size); // each tooth narrows to a point at the top
                    float off = Mathf.Abs(local - 3.5f);
                    Color c = off > half + 0.5f ? clear : off > half - 0.5f ? edge : y > 11 ? tip : body;
                    texture.SetPixel(x, y, c);
                }
            texture.Apply();
            art = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            return art;
        }
    }
}
