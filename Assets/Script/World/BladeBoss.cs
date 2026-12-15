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
    //   grey = vanishes and strikes from behind.
    // From half health: one more lunge, a second row of swords between the first, and it vanishes twice.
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
        [SerializeField] private AudioClip swingSound;
        [SerializeField] private AudioClip vanishSound;
        [SerializeField] private AudioClip swordsSound;

        private static readonly Color LungeColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color SwordsColor = new Color(0.75f, 0.25f, 1f);
        private static readonly Color StrikeColor = new Color(0.45f, 0.45f, 0.5f);

        // redblade_Attack.anim: the sword is raised until RaisedPoint, then comes down.
        private const float ClipLength = 0.917f;
        private const float RaisedPoint = 0.68f;
        private const float StrikePoint = 0.73f;

        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Lunges, Swords, Vanish };

        protected override void Awake()
        {
            base.Awake();
            blade.enabled = false;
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
            float first = room.min.x + Mathf.Repeat(target - room.min.x, swordSpacing);
            for (float x = first; x < room.max.x; x += swordSpacing)
            {
                BulletController sword = Instantiate(fallingSwordPrefab, new Vector3(x, room.min.y + swordHeight, 0f), fallingSwordPrefab.transform.rotation)
                    .GetComponent<BulletController>();
                sword.Direction = Vector2.down;
                sword.enabled = false; // hangs there until its Start runs
                swords.Add(sword);
            }
            yield return new WaitForSeconds(swordHang * Pace);

            PlaySound(swordsSound);
            foreach (BulletController sword in swords)
            {
                if (sword != null) sword.enabled = true;
            }
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator Vanish()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++)
            {
                PlaySound(vanishSound);
                yield return Fade(1f, 0f, 0.35f);
                rigidbody2D.simulated = false; // can't be hit or bumped into while away
                yield return new WaitForSeconds(0.35f * Pace);

                // Behind the player, or in front when the wall is too close.
                float behind = Mathf.Abs(Mathf.DeltaAngle(player.eulerAngles.y, 180f)) < 90f ? 1f : -1f;
                float margin = body.size.x * Mathf.Abs(transform.localScale.x) / 2f + 0.5f;
                float x = player.position.x + behind * strikeDistance;
                if (x < room.min.x + margin || x > room.max.x - margin) x = player.position.x - behind * strikeDistance;
                MoveTo(x);
                FacePlayer();
                MoveTo(x);
                rigidbody2D.simulated = true;

                PlaySound(vanishSound);
                yield return Fade(0f, 1f, 0.15f);
                yield return RaiseSword(StrikeColor, strikeWarning);
                yield return Swing(FacePlayer() * lungeSpeed * 0.5f, swingTime);
            }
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
