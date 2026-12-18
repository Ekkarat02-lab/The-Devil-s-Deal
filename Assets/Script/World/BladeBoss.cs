using System;
using System.Collections;
using System.Collections.Generic;
using Script.Enemy;
using Script.player;
using UnityEngine;

namespace Script.World
{
    // Boss of the castle (Prefab/Enemy/BladeBoss):
    //   yellow = lunging slashes one after another, purple = swords fall from the ceiling, one of them on the player,
    //   grey = vanishes and strikes from behind, blue = throws swords along the floor (jump) or at head height (don't),
    //   green = swords gather above the player and fly at them one by one, orange = drops on the player from above,
    //   red = waits to be hit, and answers from behind.
    // From half health there is more of each, the drop sends a sword out to both sides, and a harmless mirror image
    // strikes from the other side: the violet one you can see through.
    public class BladeBoss : Boss
    {
        [Header("Moves")]
        [Tooltip("The sword: a trigger tagged Enemy that only hurts during a swing")]
        [SerializeField] private Collider2D blade;
        [SerializeField] private float swingTime = 0.3f;
        [SerializeField] private float lungeSpeed = 18f;
        [SerializeField] private float lungeTime = 0.4f;
        [Tooltip("Warning before the second and third lunge")]
        [SerializeField] private float lungeGap = 0.65f;
        [SerializeField] private GameObject fallingSwordPrefab;
        [Tooltip("Distance between two falling swords; half of it is the safe spot")]
        [SerializeField] private float swordSpacing = 6f;
        [Tooltip("How high above the floor they hang: must be on screen")]
        [SerializeField] private float swordHeight = 12f;
        [Tooltip("Seconds the swords hang in the air before they fall")]
        [SerializeField] private float swordHang = 0.9f;
        [Tooltip("How far behind the player it appears")]
        [SerializeField] private float strikeDistance = 6f;
        [Tooltip("Seconds between appearing behind the player and the strike")]
        [SerializeField] private float strikeWarning = 0.6f;
        [Tooltip("Phase 2, with a mirror image on the other side: time to see which one is real")]
        [SerializeField] private float imageWarning = 0.85f;
        [SerializeField] private float thrownSpeed = 15f;
        [Tooltip("Swords that gather above the player; two more in phase 2")]
        [SerializeField] private int huntCount = 5;
        [SerializeField] private float huntSpeed = 23f;
        [Tooltip("Seconds between two of them: one must have landed before the next flies, or stepping aside runs into it")]
        [SerializeField] private float huntGap = 0.65f;
        [SerializeField] private float plungeHeight = 9f;
        [SerializeField] private float plungeSpeed = 30f;
        [Tooltip("Seconds it waits to be hit")]
        [SerializeField] private float counterTime = 1.3f;
        [SerializeField] private AudioClip swingSound;
        [SerializeField] private AudioClip vanishSound;
        [SerializeField] private AudioClip swordsSound;

        private static readonly Color LungeColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color SwordsColor = new Color(0.75f, 0.25f, 1f);
        private static readonly Color StrikeColor = new Color(0.45f, 0.45f, 0.5f);
        private static readonly Color ThrowColor = new Color(0.25f, 0.55f, 1f);
        private static readonly Color HuntColor = new Color(0.2f, 1f, 0.35f);
        private static readonly Color PlungeColor = new Color(1f, 0.5f, 0.1f);
        private static readonly Color CounterColor = new Color(1f, 0.1f, 0.1f);
        private static readonly Color ImageColor = new Color(0.7f, 0.55f, 1f, 0.65f);
        private static readonly Color SteelColor = new Color(0.8f, 0.9f, 1f);
        private static readonly Color SmokeColor = new Color(0.8f, 0.65f, 1f);

        // Above the floor: one to jump over, one that passes over a standing player.
        private const float LowThrow = 1.2f;
        private const float HighThrow = 5f;
        private const float HuntRadius = 9f;
        private const float HuntFollowSpeed = 9f;

        // redblade_Attack.anim: the sword is raised until RaisedPoint, then comes down.
        private const float ClipLength = 0.917f;
        private const float RaisedPoint = 0.68f;
        private const float StrikePoint = 0.73f;

        protected override string DefaultTitle => "The Red Blade";
        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Lunges, Swords, Vanish, Throws, Hunt, Plunge, Counter };
        protected override bool IsRanged(int move) => move == 1 || move == 3 || move == 4; // Swords, Throws, Hunt

        private readonly List<BulletController> hanging = new List<BulletController>();
        private float huntX; // the middle of the swords above the player
        private SpriteRenderer image;
        private float mirrorX;

        protected override void Awake()
        {
            base.Awake();
            blade.enabled = false;
        }

        // The swords it had not thrown yet would hang there forever.
        protected override void Interrupt()
        {
            base.Interrupt();
            blade.enabled = false;
            LowerSword();
            foreach (BulletController sword in hanging)
            {
                if (sword != null) Destroy(sword.gameObject);
            }
            hanging.Clear();
            RemoveImage();
        }

        // Bent over the sword: the last picture of the attack.
        protected override void Kneel()
        {
            PlayAttack(0.95f, 0.96f, 1f);
            animator.speed = 0f;
        }

        private void ShowImage(float x)
        {
            mirrorX = x;
            image = new GameObject("Mirror Image").AddComponent<SpriteRenderer>();
            image.sortingLayerID = sprite.sortingLayerID;
            image.sortingOrder = sprite.sortingOrder;
            LateUpdate();
        }

        private void RemoveImage()
        {
            if (image != null) Destroy(image.gameObject);
            image = null;
        }

        // Does what the boss does, mirrored.
        private void LateUpdate()
        {
            if (image == null) return;
            image.sprite = sprite.sprite;
            image.flipX = sprite.flipX;
            Color color = ImageColor;
            color.a *= sprite.color.a;
            image.color = color;
            Vector3 position = transform.position;
            image.transform.position = new Vector3(2f * mirrorX - position.x, position.y, position.z);
            Vector3 scale = transform.localScale;
            image.transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
        }

        // Hangs there, harmless, until Launch.
        private BulletController Hang(Vector2 position, Vector2 direction, float speed)
        {
            BulletController sword = Instantiate(fallingSwordPrefab, position, Quaternion.identity).GetComponent<BulletController>();
            Aim(sword, direction);
            sword.bulletSpeed = speed;
            sword.enabled = false; // it flies when its Start runs
            sword.GetComponent<Collider2D>().enabled = false;
            EnemyFx.Trail(sword.gameObject, SteelColor, 0.5f);
            hanging.Add(sword);
            return sword;
        }

        private static void Aim(BulletController sword, Vector2 direction)
        {
            sword.Direction = direction;
            sword.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, direction)); // the art points down
        }

        private void Launch(BulletController sword)
        {
            hanging.Remove(sword);
            sword.GetComponent<Collider2D>().enabled = true;
            sword.enabled = true;
        }

        private IEnumerator Lunges()
        {
            for (int i = 0; i < (phaseTwo ? 3 : 2) && PlayerAlive; i++)
            {
                float direction = FacePlayer();
                yield return RaiseSword(LungeColor, i == 0 ? windup : lungeGap);
                yield return Swing(direction * lungeSpeed, lungeTime);
            }
        }

        private IEnumerator Swords()
        {
            FacePlayer();
            yield return RaiseSword(SwordsColor, windup);
            animator.speed = 0f; // holds it up while they fall
            float target = player.position.x;
            for (int i = 0; i < (phaseTwo ? 2 : 1); i++)
            {
                yield return SwordRow(target + i * swordSpacing / 2f);
            }
            LowerSword();
        }

        private IEnumerator SwordRow(float target)
        {
            List<BulletController> swords = new List<BulletController>();
            float swordSpeed = fallingSwordPrefab.GetComponent<BulletController>().bulletSpeed;
            float first = room.min.x + Mathf.Repeat(target - room.min.x, swordSpacing);
            for (float x = first; x < room.max.x; x += swordSpacing)
            {
                swords.Add(Hang(new Vector2(x, room.min.y + swordHeight), Vector2.down, swordSpeed));
            }
            yield return new WaitForSeconds(swordHang * Pace);

            PlaySound(swordsSound);
            foreach (BulletController sword in swords) Launch(sword);
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator Vanish()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++) yield return StrikeFromBehind();
        }

        private IEnumerator StrikeFromBehind()
        {
            yield return Disappear();

            // Behind the player, or in front when the wall is too close.
            float behind = Mathf.Abs(Mathf.DeltaAngle(player.eulerAngles.y, 180f)) < 90f ? 1f : -1f;
            float x = player.position.x + behind * strikeDistance;
            float front = player.position.x - behind * strikeDistance;
            bool mirrored = phaseTwo && x == InsideRoom(x) && front == InsideRoom(front); // cornered: it could only be the other one
            if (x != InsideRoom(x) || mirrored && UnityEngine.Random.value < 0.5f) x = front;
            MoveTo(x);
            FacePlayer();
            MoveTo(x);
            rigidbody2D.simulated = true;
            if (mirrored) ShowImage(player.position.x);

            Smoke();
            PlaySound(vanishSound);
            yield return Fade(0f, 1f, 0.15f);
            yield return RaiseSword(StrikeColor, mirrored ? imageWarning / Pace : strikeWarning);
            yield return Swing(FacePlayer() * lungeSpeed * 0.5f, swingTime);
            RemoveImage();
        }

        // Where it vanishes or comes back.
        private void Smoke() => EnemyFx.Burst(sprite, body.bounds.center, SmokeColor, 50, 6f, 0.7f, -0.3f);

        private IEnumerator Disappear()
        {
            Smoke();
            PlaySound(vanishSound);
            yield return Fade(1f, 0f, 0.35f);
            rigidbody2D.simulated = false; // can't be hit or bumped into while away
            yield return new WaitForSeconds(0.35f * Pace);
        }

        private float InsideRoom(float x)
        {
            float margin = body.size.x * Mathf.Abs(transform.localScale.x) / 2f + 0.5f;
            return Mathf.Clamp(x, room.min.x + margin, room.max.x - margin);
        }

        private IEnumerator Throws()
        {
            for (int i = 0; i < (phaseTwo ? 3 : 2) && PlayerAlive; i++)
            {
                float direction = FacePlayer();
                float height = UnityEngine.Random.value < 0.5f ? LowThrow : HighThrow;
                // It hangs at its height during the warning, so the player sees whether to jump.
                BulletController sword = Hang(new Vector2(BodyX + direction * 3.5f, room.min.y + height), Vector2.right * direction, thrownSpeed);
                yield return RaiseSword(ThrowColor, i == 0 ? windup : lungeGap / Pace); // not faster in phase 2: the player must land in between
                Launch(sword);
                yield return Swing(direction * 3f, swingTime);
            }
        }

        private IEnumerator Hunt()
        {
            FacePlayer();
            yield return RaiseSword(HuntColor, windup);
            animator.speed = 0f; // holds it up until the last one has flown
            List<BulletController> swords = new List<BulletController>();
            Vector2 centre = player.position;
            huntX = centre.x;
            int count = huntCount + (phaseTwo ? 2 : 0);
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.Lerp(115f, 65f, i / (count - 1f)) * Mathf.Deg2Rad;
                Vector2 position = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * HuntRadius;
                position.x = Mathf.Clamp(position.x, room.min.x + 1f, room.max.x - 1f);
                swords.Add(Hang(position, centre - position, huntSpeed));
                yield return new WaitForSeconds(0.08f);
            }
            yield return FollowPlayer(swords, 0.4f * Pace);

            while (swords.Count > 0)
            {
                BulletController sword = swords[0];
                swords.RemoveAt(0);
                Aim(sword, ((Vector2)(player.position - sword.transform.position)).normalized);
                PlaySound(swingSound);
                Launch(sword);
                yield return FollowPlayer(swords, huntGap);
            }
            LowerSword();
        }

        // Swords left behind would fly nearly flat along the floor: no way to step aside, least of all in a corner.
        private IEnumerator FollowPlayer(List<BulletController> swords, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float before = huntX;
                huntX = Mathf.MoveTowards(huntX, player.position.x, HuntFollowSpeed * Time.deltaTime);
                foreach (BulletController sword in swords) if (sword != null) sword.transform.position += Vector3.right * (huntX - before); // one may be gone (another boss died)
                yield return null;
            }
        }

        private IEnumerator Plunge()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++) yield return PlungeOnce();
        }

        private IEnumerator PlungeOnce()
        {
            float floor = transform.position.y;
            yield return Disappear();

            FacePlayer();
            MoveTo(InsideRoom(player.position.x));
            transform.position += Vector3.up * plungeHeight;
            rigidbody2D.position = transform.position;
            airborne = true;
            rigidbody2D.gravityScale = 0f;
            rigidbody2D.simulated = true;
            rigidbody2D.linearVelocity = Vector2.zero;
            Smoke();
            PlaySound(vanishSound);
            yield return Fade(0f, 1f, 0.15f);
            yield return RaiseSword(PlungeColor, strikeWarning);

            animator.speed = 0f;
            float giveUpAt = Time.time + 2f;
            while (rigidbody2D.position.y > floor + 0.1f && Time.time < giveUpAt)
            {
                rigidbody2D.linearVelocity = Vector2.down * plungeSpeed; // every step: hitting the player would stop it
                yield return new WaitForFixedUpdate();
            }
            airborne = false;
            rigidbody2D.gravityScale = gravityScale;

            PlaySound(swordsSound);
            CameraFollow.Shake(0.3f, 0.35f);
            EnemyFx.Burst(sprite, new Vector2(BodyX, body.bounds.min.y), PlungeColor, 40, 9f, 0.6f, 2f);
            if (phaseTwo)
            {
                Vector2 low = new Vector2(BodyX, room.min.y + LowThrow);
                Launch(Hang(low, Vector2.left, thrownSpeed));
                Launch(Hang(low, Vector2.right, thrownSpeed));
            }
            yield return new WaitForSeconds(0.3f);
            LowerSword();
        }

        private IEnumerator Counter()
        {
            FacePlayer();
            yield return RaiseSword(CounterColor, windup * 0.5f);
            animator.speed = 0f;
            float before = Health;
            bool wasHit = false;
            IEnumerator stance = Warn(CounterColor, counterTime, Vector3.one);
            while (!wasHit && stance.MoveNext())
            {
                yield return stance.Current;
                wasHit = Health < before;
            }
            LowerSword();
            if (wasHit && PlayerAlive) yield return StrikeFromBehind();
        }

        // The body has no physics while it is away: move the transform, rigidbody2D.position would wait for a step.
        private void MoveTo(float x)
        {
            float offset = body.offset.x * transform.localScale.x;
            transform.position = new Vector3(x - offset, transform.position.y, transform.position.z);
            rigidbody2D.position = transform.position;
        }

        private IEnumerator RaiseSword(Color color, float seconds)
        {
            seconds *= Pace;
            PlayAttack(0f, RaisedPoint, seconds);
            yield return Warn(color, seconds, Vector3.one);
        }

        private void PlayAttack(float from, float to, float seconds)
        {
            animator.SetBool(AttackParameter, true); // or the controller leaves the attack state by itself
            animator.speed = (to - from) * ClipLength / seconds;
            animator.Play("redblade_attack", 0, from);
        }

        private void LowerSword()
        {
            animator.SetBool(AttackParameter, false);
            animator.speed = 1f;
            animator.Play("redblade_walk");
        }

        // Moves until the time is up or a wall stops it; the blade hurts all the way.
        private IEnumerator Swing(float speed, float seconds)
        {
            PlaySound(swingSound);
            EnemyFx.Burst(sprite, new Vector2(BodyX, body.bounds.min.y), EnemyFx.Dust, 10, 4f, 0.4f, 1f);
            PlayAttack(StrikePoint, 0.99f, seconds + 0.1f);
            blade.enabled = true;
            velocityX = speed;
            float end = Time.time + seconds;
            yield return new WaitForFixedUpdate();
            while (Time.time < end && !LedgeCheck.Blocked(body, Mathf.Sign(speed), LedgeCheck.DefaultGround))
            {
                yield return new WaitForFixedUpdate();
            }
            velocityX = 0f;
            CameraFollow.Shake(0.1f, 0.1f);
            yield return new WaitForSeconds(0.1f);
            blade.enabled = false;
            LowerSword();
        }
    }
}
