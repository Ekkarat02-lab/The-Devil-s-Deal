using System.Collections.Generic;
using Script.Enemy;
using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // The floor around a checkpoint flag (Checkpoint adds this). In it the player can't be hurt (PlayerHealth), heals
    // slowly, is saved and can open the shop (PauseMenu). Enemies don't notice them there (EnemySight, EnemyBrain.Alerted),
    // turn round at its edge (LedgeCheck.Blocked) and are pushed out; in return the player's hits do nothing from inside.
    public class SafeZone : MonoBehaviour
    {
        private const float HalfWidth = 7f, Height = 7f, HealEvery = 1f, HealShare = 0.1f, PushSpeed = 10f;
        private static readonly Color Tint = new Color(0.45f, 1f, 0.6f, 0.3f);
        private static readonly List<SafeZone> all = new List<SafeZone>();
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[4];
        private static readonly Collider2D[] found = new Collider2D[16];
        private static SafeZone current;
        private static Sprite light;

        public static bool PlayerInside => current != null; // false again once a scene reload destroys the zone

        private Rect area;
        private bool openLeft, openRight; // no wall at that end: enemies are pushed out there
        private float nextHeal;

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            // Old levels have flags whose pivot is inside rock: then from the flag's picture.
            SpriteRenderer like = GetComponentInChildren<SpriteRenderer>();
            Vector2 flag = (Vector2)transform.position + Vector2.up;
            if (like != null && Physics2D.OverlapPoint(flag, LedgeCheck.DefaultGround) is Collider2D rock && !rock.isTrigger) flag = like.bounds.center;
            float drop = Reach(flag, Vector2.down, 8f);
            float floor = drop < 8f ? flag.y - drop : like != null ? like.bounds.min.y : flag.y;
            Vector2 chest = new Vector2(flag.x, floor + 1.5f);
            float left = Reach(chest, Vector2.left, HalfWidth), right = Reach(chest, Vector2.right, HalfWidth);
            openLeft = left >= HalfWidth;
            openRight = right >= HalfWidth;
            area = Rect.MinMaxRect(flag.x - left, floor, flag.x + right, chest.y + Reach(chest, Vector2.up, Height - 1.5f));

            // An enemy that lives here keeps its place: the zone ends short of it.
            foreach (EnemyRecieveDamage enemy in FindObjectsByType<EnemyRecieveDamage>(FindObjectsSortMode.None))
            {
                Vector2 at = enemy.transform.position;
                if (!area.Contains(at)) continue;
                if (at.x > flag.x) { area.xMax = Mathf.Max(flag.x + 2f, at.x - 2f); openRight = true; }
                else { area.xMin = Mathf.Min(flag.x - 2f, at.x + 2f); openLeft = true; }
            }

            // Not children of the flag: it tints and pops its own sprites when reached.
            Glow(area.center.x, area.width, Tint, like);
            Color post = new Color(Tint.r, Tint.g, Tint.b, 0.8f);
            Glow(area.xMin, 0.12f, post, like);
            Glow(area.xMax, 0.12f, post, like);
        }

        // To the first wall that way. The player is on the Default layer like some walls; a hit at 0 is rock the ray began in.
        private static float Reach(Vector2 from, Vector2 direction, float max)
        {
            ContactFilter2D walls = new ContactFilter2D { useTriggers = false };
            walls.SetLayerMask(LedgeCheck.DefaultGround);
            int count = Physics2D.Raycast(from, direction, walls, hits, max);
            for (int i = 0; i < count; i++) if (hits[i].distance > 0.01f && !hits[i].collider.CompareTag("Player")) return hits[i].distance;
            return max;
        }

        // Light rising from the floor, fading out upwards.
        private void Glow(float x, float width, Color color, SpriteRenderer like)
        {
            if (light == null)
            {
                const int size = 16;
                Texture2D texture = new Texture2D(1, size) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++) texture.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - y / (size - 1f), 2f)));
                texture.Apply();
                light = Sprite.Create(texture, new Rect(0, 0, 1, size), new Vector2(0.5f, 0f), size);
            }

            SpriteRenderer glow = new GameObject("Safe Zone Light").AddComponent<SpriteRenderer>();
            glow.transform.position = new Vector3(x, area.yMin, transform.position.z);
            glow.transform.localScale = new Vector3(width * 16f, area.height, 1f);
            glow.sprite = light;
            glow.color = color;
            if (like != null)
            {
                glow.sortingLayerID = like.sortingLayerID;
                glow.sortingOrder = like.sortingOrder - 1;
            }
        }

        private void Update()
        {
            PlayerHealth player = PlayerHealth.instance;
            // Touching the flag counts too: old levels have flags half buried, where the floor found is not the one walked on.
            bool inside = player != null && player.gameObject.activeInHierarchy && !player.IsDead && (area.Contains(player.transform.position) ||
                player.TryGetComponent(out Collider2D body) && GetComponent<Collider2D>().bounds.Intersects(body.bounds));
            if (inside && current == null) // not while in a neighbour that overlaps: they would take turns saving
            {
                current = this;
                nextHeal = Time.time + HealEvery;
                GetComponent<Checkpoint>().Reach(player.transform);
                if (player.TryGetComponent(out PlayerHUD hud))
                    hud.ShowMessage("Safe zone\n<size=60%>" + Keys.Name(Keys.Act.Shop) + ": shop and upgrades</size>", 3f);
            }
            else if (!inside && current == this) current = null;

            if (current == this && Time.time >= nextHeal)
            {
                nextHeal = Time.time + HealEvery;
                player.HealFromPotion(Mathf.CeilToInt(player.MaxHealth * HealShare));
            }
        }

        private void FixedUpdate()
        {
            if (!openLeft && !openRight) return; // walled in: nothing walks in, and there is nowhere to push it
            ContactFilter2D enemies = new ContactFilter2D { useTriggers = false };
            enemies.SetLayerMask(1 << 7);
            int count = Physics2D.OverlapBox(area.center, area.size, 0f, enemies, found);
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D body = found[i].attachedRigidbody;
                if (body == null || !body.TryGetComponent(out EnemyRecieveDamage _)) continue;
                bool toLeft = openLeft && (!openRight || body.position.x < area.center.x);
                body.position += (toLeft ? Vector2.left : Vector2.right) * (PushSpeed * Time.fixedDeltaTime);
            }
        }

        // For patrols: the way ahead is a safe zone.
        public static bool Blocks(Bounds body, float directionX) =>
            Covers(new Vector2(directionX > 0f ? body.max.x + 0.3f : body.min.x - 0.3f, body.center.y));

        public static bool Covers(Vector2 point)
        {
            foreach (SafeZone zone in all) if (zone.area.Contains(point)) return true;
            return false;
        }
    }
}
