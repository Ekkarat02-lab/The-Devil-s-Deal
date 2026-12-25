using System;
using System.Collections;
using System.Collections.Generic;
using Script.Enemy;
using Script.player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Script.World
{
    // The giant spider at the bottom of the Silk Hollows (Prefab/Enemy/BroodBoss):
    //   red = pounces onto the spot where the player stood, yellow = skitters from wall to wall (jump over it),
    //   white = lobs balls of web that land around the player, purple = climbs to the ceiling on a thread,
    //   follows the player along it and drops (the shadow on the floor shows where), green = lays a clutch that
    //   hatches into spiderlings scuttling along the floor (jump or cut them), orange = spits venom up into the air
    //   that rains down where the sparks were (stand between them).
    // From half health there is more of each, and the landings send venom along the floor.
    public class BroodBoss : Boss // CerberusBoss reuses its moves
    {
        [Header("Moves")]
        [Tooltip("Shot used for web, venom and spiderlings (the Devil's fireball): its picture is swapped")]
        [SerializeField] private GameObject shotPrefab;
        [SerializeField] private Sprite spiderlingArt;
        [SerializeField] private float pounceTime = 0.8f;
        [SerializeField] private float skitterSpeed = 19f;
        [SerializeField] private float lobTime = 1.1f;
        [SerializeField] private float shotGravity = 2.5f;
        [SerializeField] private float dropSpeed = 32f;
        [SerializeField] private float spiderlingSpeed = 9f;
        [Tooltip("Distance between two venom drops: room to stand between")]
        [SerializeField] private float venomSpacing = 4.5f;
        [SerializeField] private AudioClip spitSound;
        [SerializeField] private AudioClip slamSound;
        [SerializeField] private AudioClip skitterSound;

        private static readonly Color PounceColor = new Color(1f, 0.2f, 0.15f);
        private static readonly Color SkitterColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color WebColor = new Color(0.95f, 0.95f, 1f);
        private static readonly Color DropColor = new Color(0.7f, 0.3f, 1f);
        private static readonly Color BroodColor = new Color(0.35f, 1f, 0.45f);
        private static readonly Color VenomColor = new Color(1f, 0.55f, 0.1f);

        private ContactFilter2D floorFilter;
        private LineRenderer thread;

        protected override string DefaultTitle => "The Broodmother";
        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Pounce, Skitter, Webs, Drop, Brood, Venom };
        protected override bool IsRanged(int move) => move == 2 || move == 4 || move == 5; // Webs, Brood, Venom

        protected override void Awake()
        {
            base.Awake();
            floorFilter = new ContactFilter2D { useTriggers = false };
            floorFilter.SetLayerMask(LedgeCheck.DefaultGround);
            floorFilter.SetNormalAngle(45f, 135f);
        }

        protected override void Interrupt()
        {
            base.Interrupt();
            if (thread != null) Destroy(thread.gameObject);
        }

        private float Floor => room.min.y; // the arena is flat

        protected IEnumerator Pounce()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++)
            {
                FacePlayer();
                yield return Warn(PounceColor, windup * Pace, new Vector3(1.15f, 0.75f, 1f));
                airborne = true;
                float gravity = -Physics2D.gravity.y * gravityScale;
                rigidbody2D.linearVelocity = new Vector2((AimAhead(pounceTime) - BodyX) / pounceTime, gravity * pounceTime / 2f);
                yield return new WaitForSeconds(pounceTime / 2f);
                yield return Land();
            }
        }

        // Falls until it stands again, then shakes the room; from phase 2 venom runs off to both sides.
        private IEnumerator Land()
        {
            float giveUpAt = Time.time + 3f;
            while (!rigidbody2D.IsTouching(floorFilter) && Time.time < giveUpAt) yield return new WaitForFixedUpdate();
            airborne = false;
            rigidbody2D.linearVelocity = Vector2.zero;
            PlaySound(slamSound);
            CameraFollow.Shake(0.3f, 0.35f);
            EnemyFx.Burst(sprite, new Vector2(BodyX, body.bounds.min.y), PounceColor, 40, 8f, 0.6f, 2f);
            SpriteFx.Play(SpriteFx.Kind.Explosion, new Vector2(BodyX, body.bounds.min.y + 1.5f), 5f, sprite);
            if (phaseTwo)
            {
                Vector2 low = new Vector2(BodyX, Floor + 0.6f);
                Shoot(low, Vector2.left, 11f, VenomColor);
                Shoot(low, Vector2.right, 11f, VenomColor);
            }
            yield return new WaitForSeconds(0.35f);
        }

        protected IEnumerator Skitter()
        {
            for (int i = 0; i < (phaseTwo ? 3 : 2) && PlayerAlive; i++)
            {
                float direction = FacePlayer();
                velocityX = -direction * 2f; // draws back
                yield return Warn(SkitterColor, (i == 0 ? windup : windup * 0.6f) * Pace, new Vector3(1.1f, 0.9f, 1f));
                PlaySound(skitterSound);
                velocityX = direction * skitterSpeed;
                float giveUpAt = Time.time + 4f;
                yield return new WaitForFixedUpdate();
                while (!LedgeCheck.Blocked(body, direction, LedgeCheck.DefaultGround) && Time.time < giveUpAt)
                {
                    if (Random.value < 0.3f) EnemyFx.Burst(sprite, new Vector2(BodyX, body.bounds.min.y), EnemyFx.Dust, 3, 3f, 0.3f, 1f);
                    yield return new WaitForFixedUpdate();
                }
                velocityX = 0f;
                CameraFollow.Shake(0.15f, 0.2f);
                yield return new WaitForSeconds(0.3f * Pace);
            }
        }

        private IEnumerator Webs()
        {
            for (int volley = 0; volley < (phaseTwo ? 2 : 1) && PlayerAlive; volley++)
            {
                FacePlayer();
                yield return Warn(WebColor, (volley == 0 ? windup : windup * 0.6f) * Pace, new Vector3(0.9f, 1.15f, 1f));
                PlaySound(spitSound);
                Vector2 mouth = new Vector2(BodyX, body.bounds.max.y);
                // Around where the player is now: the middle one on them, the others a step either side.
                float[] spread = phaseTwo ? new[] { -6f, -3f, 0f, 3f, 6f } : new[] { -4f, 0f, 4f };
                foreach (float dx in spread) Lob(mouth, Mathf.Clamp(player.position.x + dx, room.min.x + 0.5f, room.max.x - 0.5f), WebColor);
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator Drop()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++)
            {
                yield return Warn(DropColor, windup * 0.6f * Pace, new Vector3(0.85f, 1.2f, 1f));
                // Up on a thread to just under the ceiling.
                float ceiling = room.max.y - body.size.y * Mathf.Abs(transform.localScale.y) - 0.5f;
                airborne = true;
                rigidbody2D.gravityScale = 0f;
                thread = new GameObject("Thread").AddComponent<LineRenderer>();
                thread.material = new Material(Shader.Find("Sprites/Default"));
                thread.startWidth = thread.endWidth = 0.08f;
                thread.startColor = thread.endColor = new Color(1f, 1f, 1f, 0.7f);
                thread.sortingLayerID = sprite.sortingLayerID;
                thread.sortingOrder = sprite.sortingOrder - 1;
                while (rigidbody2D.position.y < ceiling)
                {
                    rigidbody2D.linearVelocity = Vector2.up * 18f;
                    UpdateThread();
                    yield return new WaitForFixedUpdate();
                }
                rigidbody2D.linearVelocity = Vector2.zero;

                // Hangs and follows the player; the shadow under it is where it will land.
                float follow = (phaseTwo ? 1.1f : 1.4f) * Pace;
                for (float t = 0f; t < follow && PlayerAlive; t += Time.fixedDeltaTime)
                {
                    float x = Mathf.MoveTowards(BodyX, player.position.x, 16f * Time.fixedDeltaTime); // keeps up with a walking player
                    rigidbody2D.linearVelocity = new Vector2((x - BodyX) / Time.fixedDeltaTime, 0f);
                    UpdateThread();
                    if (Mathf.Repeat(t, 0.15f) < Time.fixedDeltaTime) EnemyFx.Burst(sprite, new Vector2(BodyX, Floor + 0.2f), DropColor, 5, 2f, 0.4f, -1f);
                    yield return new WaitForFixedUpdate();
                }
                rigidbody2D.linearVelocity = Vector2.zero;
                yield return Warn(DropColor, 0.35f, Vector3.one); // the last moment to step aside
                Destroy(thread.gameObject);

                float giveUpAt = Time.time + 2f;
                while (!rigidbody2D.IsTouching(floorFilter) && Time.time < giveUpAt)
                {
                    rigidbody2D.linearVelocity = Vector2.down * dropSpeed; // every step: hitting the player would stop it
                    yield return new WaitForFixedUpdate();
                }
                rigidbody2D.gravityScale = gravityScale;
                yield return Land();
            }
        }

        private void UpdateThread()
        {
            if (thread == null) return;
            Vector3 top = new Vector3(BodyX, body.bounds.max.y, 0f);
            thread.SetPosition(0, top);
            thread.SetPosition(1, new Vector3(BodyX, room.max.y + 2f, 0f));
        }

        protected IEnumerator Brood()
        {
            FacePlayer();
            yield return Warn(BroodColor, windup * Pace, new Vector3(1.2f, 0.85f, 1f));
            for (int wave = 0; wave < (phaseTwo ? 2 : 1) && PlayerAlive; wave++)
            {
                PlaySound(spitSound);
                EnemyFx.Burst(sprite, new Vector2(BodyX, Floor + 0.5f), BroodColor, 30, 5f, 0.5f, 1f);
                // Out to both sides, one after another and at different speeds: jump each, or cut it.
                for (int i = 0; i < 3; i++)
                {
                    float speed = spiderlingSpeed * (0.8f + i * 0.2f);
                    Spiderling(Vector2.left, speed);
                    Spiderling(Vector2.right, speed);
                    yield return new WaitForSeconds(0.55f * Pace);
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        private void Spiderling(Vector2 direction, float speed)
        {
            // Just outside its body (a shot inside it breaks at once) and low: the floor's surface lies half a cell under the room.
            float side = body.size.x * Mathf.Abs(transform.localScale.x) / 2f + 0.8f;
            BulletController crawler = Shoot(new Vector2(BodyX + direction.x * side, Floor + 0.3f), direction, speed, BroodColor);
            crawler.destroyDelay = (room.size.x + 4f) / speed;
            if (spiderlingArt == null || !crawler.TryGetComponent(out SpriteRenderer look)) return;
            look.sprite = spiderlingArt;
            look.color = Color.white;
            look.flipX = direction.x > 0f;
            Vector3 scale = crawler.transform.localScale;
            crawler.transform.localScale = scale * (1.1f / Mathf.Max(0.01f, look.bounds.size.y)); // about a third of the player
            // The fireball's collider, grown with it, would reach into the floor and break it at once: the size of the spider.
            Vector3 world = crawler.transform.lossyScale;
            if (crawler.TryGetComponent(out BoxCollider2D box)) box.size = new Vector2(1f / world.x, 0.7f / world.y);
            else if (crawler.TryGetComponent(out CircleCollider2D circle)) circle.radius = 0.4f / world.y;
        }

        protected IEnumerator Venom()
        {
            FacePlayer();
            yield return Warn(VenomColor, windup * Pace, new Vector3(0.9f, 1.15f, 1f));
            // Where it will fall: every few steps across the room, starting at a random place, never on one spot twice.
            var spots = new List<float>();
            for (float x = room.min.x + Random.Range(1f, venomSpacing); x < room.max.x - 0.5f; x += venomSpacing * (phaseTwo ? 1f : 1.6f)) spots.Add(x);
            for (int blink = 0; blink < 3; blink++)
            {
                foreach (float x in spots) EnemyFx.Burst(sprite, new Vector2(x, Floor + 0.2f), VenomColor, 6, 2.5f, 0.35f, -1f);
                if (blink == 2) foreach (float x in spots) SpriteFx.Play(SpriteFx.Kind.Water, new Vector2(x, Floor + 1.2f), 2.5f, sprite).color = VenomColor;
                yield return new WaitForSeconds(0.25f * Pace);
            }
            PlaySound(spitSound);
            Vector2 mouth = new Vector2(BodyX, body.bounds.max.y);
            foreach (float x in spots) Lob(mouth, x, VenomColor);
            yield return new WaitForSeconds(lobTime + 0.2f);
        }

        // Thrown up in an arc that comes down at x on the floor after lobTime.
        private void Lob(Vector2 from, float x, Color color)
        {
            float gravity = -Physics2D.gravity.y * shotGravity;
            Vector2 velocity = new Vector2((x - from.x) / lobTime, (Floor + 0.4f - from.y + 0.5f * gravity * lobTime * lobTime) / lobTime);
            BulletController ball = Shoot(from, velocity.normalized, velocity.magnitude, color);
            ball.GetComponent<Rigidbody2D>().gravityScale = shotGravity;
            ball.destroyDelay = lobTime + 1f;
        }

        protected BulletController Shoot(Vector2 from, Vector2 direction, float speed, Color color)
        {
            GameObject shot = Instantiate(shotPrefab, from, Quaternion.identity);
            shot.transform.localScale *= 0.5f;
            if (shot.TryGetComponent(out SpriteRenderer look)) look.color = Color.Lerp(color, Color.white, 0.3f);
            shot.GetComponent<Rigidbody2D>().gravityScale = 0f;
            BulletController bullet = shot.GetComponent<BulletController>();
            bullet.trailColor = color;
            bullet.Direction = direction;
            bullet.bulletSpeed = speed;
            bullet.destroyDelay = 3f;
            return bullet;
        }
    }
}
