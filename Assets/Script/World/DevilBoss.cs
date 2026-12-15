using System;
using System.Collections;
using Script.Enemy;
using Script.player;
using UnityEngine;

namespace Script.World
{
    // Boss version of the Devil (Prefab/Enemy/DevilBoss):
    //   yellow = fireballs one after another, red = charge across the room, blue = leap onto the player with two floor waves.
    // From half health: more fireballs, and charge and leap come twice in a row.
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
        [SerializeField] private AudioClip shootSound;
        [SerializeField] private AudioClip chargeSound;
        [SerializeField] private AudioClip slamSound;

        private static readonly Color VolleyColor = new Color(1f, 0.9f, 0.2f);
        private static readonly Color ChargeColor = new Color(1f, 0.15f, 0.1f);
        private static readonly Color LeapColor = new Color(0.3f, 0.6f, 1f);

        private ContactFilter2D floorFilter;

        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Volley, Charge, Leap };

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

            for (int i = 0; i < (phaseTwo ? 5 : 3) && PlayerAlive; i++)
            {
                FacePlayer();
                // Always at someone standing on the floor, even while the player is in the air: then every shot can be jumped.
                Vector2 aim = new Vector2(player.position.x, body.bounds.min.y + aimHeight);
                PlaySound(shootSound);
                Shoot(firePoint.position, (aim - (Vector2)firePoint.position).normalized);
                yield return new WaitForSeconds(shotInterval * Pace);
            }
            animator.SetBool(AttackParameter, false);
        }

        private IEnumerator Charge()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++) yield return ChargeOnce();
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
            yield return new WaitForSeconds(wallStun * Pace);
        }

        private IEnumerator Leap()
        {
            for (int i = 0; i < (phaseTwo ? 2 : 1) && PlayerAlive; i++) yield return LeapOnce();
        }

        private IEnumerator LeapOnce()
        {
            FacePlayer();
            yield return Warn(LeapColor, windup * Pace, new Vector3(1.1f, 0.8f, 1f));

            // Lands where the player stood when it took off: moving away is enough to dodge.
            airborne = true;
            float gravity = -Physics2D.gravity.y * gravityScale;
            rigidbody2D.linearVelocity = new Vector2((player.position.x - BodyX) / leapTime, gravity * leapTime / 2f);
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
            float height = fireballPrefab.GetComponent<BoxCollider2D>().size.y * fireballScale;
            Vector2 floor = new Vector2(own.center.x, own.min.y + height / 2f + 0.15f);
            Shoot(floor, Vector2.left);
            Shoot(floor, Vector2.right);
            yield return new WaitForSeconds(0.3f);
        }

        private void Shoot(Vector2 from, Vector2 direction)
        {
            GameObject fireball = Instantiate(fireballPrefab, from, Quaternion.identity);
            fireball.transform.localScale *= fireballScale;
            fireball.GetComponent<Rigidbody2D>().gravityScale = 0f;
            BulletController bullet = fireball.GetComponent<BulletController>();
            bullet.Direction = direction;
            bullet.bulletSpeed = fireballSpeed;
            bullet.destroyDelay = 3f;
        }
    }
}
