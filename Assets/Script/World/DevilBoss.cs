using System;
using System.Collections;
using System.Collections.Generic;
using Script.Enemy;
using Script.player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Script.World
{
    // Boss version of the Devil (Prefab/Enemy/DevilBoss):
    //   yellow = fireballs one after another, red = charge across the room, blue = leap onto the player with two floor waves.
    //   purple = rows of fire falling from the ceiling, each with one gap, orange = a ring of fireballs all around it,
    //   green = slow fireballs that turn after the player for a while (a slash cuts them),
    //   dark orange = fire bursts up out of the floor where the player stands (sparks show where; keep moving),
    //   pink = spins out arms of fire like a wheel (walk with the gaps), dark red = breathes in, pulling the player
    //   close, then bursts (run or dash away while it pulls).
    // From phase 2: more of everything, and charge and leap come again and again.
    public class DevilBoss : Boss
    {
        [Header("Moves")]
        [Tooltip("Extra seconds stunned after a charge ends in a wall")]
        [SerializeField] private float wallStun = 0.8f;
        [SerializeField] private GameObject fireballPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireballSpeed = 14f;
        [SerializeField] private float fireballScale = 0.5f;
        [Tooltip("Seconds between two fireballs: about one jump, so each can be jumped in turn")]
        [SerializeField] private float shotInterval = 0.95f;
        [Tooltip("Fireballs aim this high above the floor")]
        [SerializeField] private float aimHeight = 1.5f;
        [SerializeField] private float chargeSpeed = 16f;
        [SerializeField] private float leapTime = 0.9f;
        [SerializeField] private float rainSpeed = 9f;
        [SerializeField] private float rainSpacing = 2.2f;
        [Tooltip("Width of the one safe gap in each row of falling fire")]
        [SerializeField] private float rainGap = 3.4f;
        [SerializeField] private int novaCount = 10;
        [SerializeField] private float seekerSpeed = 7f;
        [Tooltip("Degrees per second a seeking fireball turns towards the player")]
        [SerializeField] private float seekerTurn = 110f;
        [SerializeField] private float seekTime = 2.2f;
        [SerializeField] private AudioClip shootSound;
        [SerializeField] private AudioClip chargeSound;
        [SerializeField] private AudioClip slamSound;

        private static readonly Color VolleyColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color ChargeColor = new Color(1f, 0.15f, 0.1f);
        private static readonly Color LeapColor = new Color(0.3f, 0.6f, 1f);
        private static readonly Color RainColor = new Color(0.7f, 0.3f, 1f);
        private static readonly Color NovaColor = new Color(1f, 0.5f, 0.1f);
        private static readonly Color SeekerColor = new Color(0.3f, 1f, 0.4f);
        private static readonly Color GeyserColor = new Color(1f, 0.35f, 0.05f);
        private static readonly Color SpiralColor = new Color(1f, 0.35f, 0.8f);
        private static readonly Color InhaleColor = new Color(0.6f, 0.05f, 0.1f);

        private ContactFilter2D floorFilter;

        protected override string DefaultTitle => "The Devil";
        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Volley, Charge, Leap, Rain, Nova, Seekers, Geysers, Spiral, Inhale };
        protected override bool IsRanged(int move) => move == 0 || move == 3 || move == 5 || move == 6 || move == 7; // Volley, Rain, Seekers, Geysers, Spiral

        protected override void Awake()
        {
            base.Awake();
            floorFilter = new ContactFilter2D { useTriggers = false };
            floorFilter.SetLayerMask(LedgeCheck.DefaultGround);
            floorFilter.SetNormalAngle(45f, 135f);
        }

        private IEnumerator Volley()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            yield return Warn(VolleyColor, windup * Pace, Vector3.one);

            for (int i = 0; i < (phaseTwo ? 6 : 4) && PlayerAlive; i++)
            {
                FacePlayer();
                // Always at someone standing on the floor, even while the player is in the air: then every shot can be jumped.
                Vector2 aim = new Vector2(player.position.x, body.bounds.min.y + aimHeight);
                PlaySound(shootSound);
                EnemyFx.Burst(sprite, firePoint.position, VolleyColor, 12, 4f, 0.25f);
                Shoot(firePoint.position, (aim - (Vector2)firePoint.position).normalized);
                yield return new WaitForSeconds(shotInterval * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Charge()
        {
            for (int i = 0; i < (phaseTwo ? 3 : 2) && PlayerAlive; i++) yield return ChargeOnce();
        }

        private IEnumerator ChargeOnce()
        {
            float direction = FacePlayer();
            velocityX = -direction * 1.5f; // leans back first
            yield return Warn(ChargeColor, windup * Pace, new Vector3(0.92f, 1.04f, 1f));

            PlaySound(chargeSound);
            velocityX = direction * chargeSpeed;
            float giveUpAt = Time.time + 4f;
            yield return new WaitForFixedUpdate();
            while (!LedgeCheck.Blocked(body, direction, LedgeCheck.DefaultGround) && Time.time < giveUpAt)
            {
                yield return new WaitForFixedUpdate();
            }

            velocityX = 0f;
            PlaySound(slamSound);
            CameraFollow.Shake(0.3f, 0.3f);
            EnemyFx.Burst(sprite, new Vector2(direction > 0 ? body.bounds.max.x : body.bounds.min.x, body.bounds.center.y), ChargeColor, 30, 7f, 0.5f);
            yield return new WaitForSeconds(wallStun * Pace);
        }

        private IEnumerator Leap()
        {
            for (int i = 0; i < (phaseTwo ? 3 : 1) && PlayerAlive; i++) yield return LeapOnce();
        }

        private IEnumerator LeapOnce()
        {
            FacePlayer();
            yield return Warn(LeapColor, windup * Pace, new Vector3(1.1f, 0.8f, 1f));

            // Lands where the player stood when it took off, or ahead of one who always runs on (AimAhead).
            airborne = true;
            float gravity = -Physics2D.gravity.y * gravityScale;
            rigidbody2D.linearVelocity = new Vector2((AimAhead(leapTime) - BodyX) / leapTime, gravity * leapTime / 2f);
            yield return new WaitForSeconds(leapTime / 2f); // on the way up it still touches the floor it left
            float giveUpAt = Time.time + 3f;
            while (!rigidbody2D.IsTouching(floorFilter) && Time.time < giveUpAt)
            {
                yield return new WaitForFixedUpdate();
            }
            airborne = false;

            PlaySound(slamSound);
            CameraFollow.Shake(0.3f, 0.35f);
            Bounds own = body.bounds;
            EnemyFx.Burst(sprite, new Vector2(own.center.x, own.min.y), LeapColor, 40, 8f, 0.6f, 2f);
            SpriteFx.Play(SpriteFx.Kind.Explosion, new Vector2(own.center.x, own.min.y + 1.5f), 5f, sprite);
            float height = fireballPrefab.GetComponent<BoxCollider2D>().size.y * fireballScale;
            Vector2 floor = new Vector2(own.center.x, own.min.y + height / 2f + 0.15f);
            Shoot(floor, Vector2.left);
            Shoot(floor, Vector2.right);
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator Rain()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            yield return Warn(RainColor, windup * Pace, new Vector3(0.9f, 1.15f, 1f));
            // Just under the ceiling (the room zone can reach into it). Not the zone itself: it is a trigger.
            RaycastHit2D[] roof = new RaycastHit2D[1];
            var solid = new ContactFilter2D { useTriggers = false };
            solid.SetLayerMask(LedgeCheck.DefaultGround);
            float top = Mathf.Min(room.max.y, body.Raycast(Vector2.up, solid, roof, room.size.y) > 0 ? roof[0].point.y : room.max.y) - 1.2f;
            for (int row = 0; row < (phaseTwo ? 3 : 2) && PlayerAlive; row++)
            {
                PlaySound(shootSound);
                // The gap is near where the player is now: a few steps to reach, never standing still.
                float gap = Mathf.Clamp(player.position.x + Random.Range(-3.5f, 3.5f), room.min.x + rainGap / 2f, room.max.x - rainGap / 2f);
                for (float x = room.min.x + 0.8f; x < room.max.x - 0.5f; x += rainSpacing)
                {
                    if (Mathf.Abs(x - gap) > rainGap / 2f) EnemyFx.Burst(sprite, new Vector2(x, top), RainColor, 8, 2f, 0.4f);
                }
                yield return new WaitForSeconds(0.35f * Pace); // the sparks show where it will fall
                for (float x = room.min.x + 0.8f; x < room.max.x - 0.5f; x += rainSpacing)
                {
                    if (Mathf.Abs(x - gap) > rainGap / 2f) Shoot(new Vector2(x, top), Vector2.down, rainSpeed, RainColor);
                }
                yield return new WaitForSeconds(1.1f * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Nova()
        {
            animator.SetBool(AttackParameter, true);
            yield return Warn(NovaColor, windup * Pace, new Vector3(1.2f, 0.9f, 1f));
            for (int ring = 0; ring < (phaseTwo ? 3 : 2) && PlayerAlive; ring++)
            {
                PlaySound(slamSound);
                CameraFollow.Shake(0.2f, 0.25f);
                EnemyFx.Burst(sprite, body.bounds.center, NovaColor, 60, 12f, 0.35f);
                for (int i = 0; i < novaCount; i++)
                {
                    float angle = (i + (ring % 2) * 0.5f) * Mathf.PI * 2f / novaCount; // every other ring fills the gaps
                    Shoot(body.bounds.center, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), fireballSpeed * 0.7f, NovaColor);
                }
                yield return new WaitForSeconds(0.55f * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Seekers()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            yield return Warn(SeekerColor, windup * Pace, Vector3.one * 1.1f);
            var shots = new List<Rigidbody2D>();
            int count = phaseTwo ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                // Fanned out upwards, then they come down at the player from different sides.
                float spread = count == 1 ? 0f : Mathf.Lerp(-60f, 60f, i / (count - 1f));
                Vector2 direction = Quaternion.Euler(0f, 0f, spread) * Vector2.up;
                BulletController ball = Shoot(firePoint.position, direction, seekerSpeed, SeekerColor);
                ball.destroyDelay = seekTime + 3f;
                shots.Add(ball.GetComponent<Rigidbody2D>());
            }
            PlaySound(shootSound);
            animator.SetBool(AttackParameter, false);
            StartCoroutine(Steer(shots)); // flies on while the next move starts
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator Steer(List<Rigidbody2D> shots)
        {
            for (float t = 0f; t < seekTime && PlayerAlive; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                foreach (Rigidbody2D shot in shots.ToArray())
                {
                    if (shot == null || shot.linearVelocity == Vector2.zero || !shot.CompareTag("Enemy")) continue; // gone, not started yet, or slashed back (Mirror Blade)
                    Vector2 toPlayer = (Vector2)player.position + Vector2.up - shot.position;
                    if (toPlayer.magnitude < 2.5f) shots[shots.IndexOf(shot)] = null; // close: it commits and flies on straight, so a step aside works
                    float turn = Mathf.Clamp(Vector2.SignedAngle(shot.linearVelocity, toPlayer), -seekerTurn * Time.fixedDeltaTime, seekerTurn * Time.fixedDeltaTime);
                    shot.linearVelocity = Quaternion.Euler(0f, 0f, turn) * shot.linearVelocity;
                }
            }
        }

        private IEnumerator Geysers()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            yield return Warn(GeyserColor, windup * 0.7f * Pace, new Vector3(1.1f, 0.9f, 1f));
            float floor = body.bounds.min.y; // the arenas are flat
            for (int wave = 0; wave < (phaseTwo ? 3 : 2) && PlayerAlive; wave++)
            {
                var spots = new List<float> { player.position.x };
                if (phaseTwo) { spots.Add(player.position.x - 6f); spots.Add(player.position.x + 6f); }
                for (int i = 0; i < spots.Count; i++) spots[i] = Mathf.Clamp(spots[i], room.min.x + 1f, room.max.x - 1f);
                for (int blink = 0; blink < 3; blink++) // where it will burst
                {
                    foreach (float x in spots) EnemyFx.Burst(sprite, new Vector2(x, floor + 0.2f), GeyserColor, 10, 3f, 0.35f, -1f);
                    yield return new WaitForSeconds(0.22f * Pace);
                }
                PlaySound(slamSound);
                CameraFollow.Shake(0.15f, 0.2f);
                foreach (float x in spots)
                {
                    SpriteFx.Play(SpriteFx.Kind.Fire, new Vector2(x, floor + 2.5f), 5f, sprite);
                    for (int h = 0; h < 4; h++) Shoot(new Vector2(x, floor + 0.4f + h * 1.1f), Vector2.up, 18f, GeyserColor);
                }
                yield return new WaitForSeconds(0.45f * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Spiral()
        {
            animator.SetBool(AttackParameter, true);
            yield return Warn(SpiralColor, windup * Pace, Vector3.one * 1.15f);
            int arms = phaseTwo ? 3 : 2;
            float angle = Random.value * 360f;
            for (float t = 0f; t < 2.2f && PlayerAlive; t += 0.13f)
            {
                for (int arm = 0; arm < arms; arm++)
                {
                    float radians = (angle + arm * 360f / arms) * Mathf.Deg2Rad;
                    Shoot(body.bounds.center, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)), fireballSpeed * 0.55f, SpiralColor);
                }
                angle += 24f;
                yield return new WaitForSeconds(0.13f);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Inhale()
        {
            FacePlayer();
            animator.SetBool(AttackParameter, true);
            Rigidbody2D target = player.GetComponent<Rigidbody2D>();
            float pull = phaseTwo ? 5.5f : 4f, nextPuff = 0f;
            IEnumerator breath = Warn(InhaleColor, 1.4f * Pace, new Vector3(1.15f, 1.1f, 1f));
            while (breath.MoveNext())
            {
                yield return breath.Current;
                if (target == null || !PlayerAlive) continue;
                float dx = BodyX - target.position.x;
                if (Mathf.Abs(dx) > 1.5f) target.position += Vector2.right * (Mathf.Sign(dx) * pull * Time.deltaTime); // a pull, not a grab: running away wins
                if (Time.time >= nextPuff)
                {
                    nextPuff = Time.time + 0.15f;
                    EnemyFx.Burst(sprite, Vector2.Lerp(target.position, body.bounds.center, Random.value), InhaleColor, 4, 1.5f, 0.3f);
                }
            }
            PlaySound(slamSound);
            CameraFollow.Shake(0.35f, 0.4f);
            EnemyFx.Burst(sprite, body.bounds.center, InhaleColor, 80, 14f, 0.4f);
            for (int i = 0; i < 14; i++)
            {
                float radians = i * Mathf.PI * 2f / 14f;
                Shoot(body.bounds.center, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)), fireballSpeed * 1.1f, InhaleColor).destroyDelay = 0.45f; // reaches about 7
            }
            animator.SetBool(AttackParameter, false);
            yield return new WaitForSeconds(0.4f);
        }

        private BulletController Shoot(Vector2 from, Vector2 direction, float speed = 0f, Color? trail = null)
        {
            GameObject fireball = Instantiate(fireballPrefab, from, Quaternion.identity);
            EnemyFx.Trail(fireball, trail ?? VolleyColor);
            fireball.transform.localScale *= fireballScale;
            fireball.GetComponent<Rigidbody2D>().gravityScale = 0f;
            BulletController bullet = fireball.GetComponent<BulletController>();
            bullet.Direction = direction;
            bullet.bulletSpeed = speed > 0f ? speed : fireballSpeed;
            bullet.destroyDelay = 3f;
            return bullet;
        }
    }
}
