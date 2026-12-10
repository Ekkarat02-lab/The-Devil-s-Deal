using System.Collections;
using UnityEngine;

namespace Script.PlayerAttack
{
    public class Attack : MonoBehaviour
    {
        public float MinDamage => minDamage;
        public float MaxDamage => maxDamage;

        [Header("Attack")]
        [Tooltip("Kept for existing Inspector data. Attacks are now gated by animation completion.")]
        public float fireRate = 0.2f;
        [SerializeField] private float hitDelay = 0.15f;
        [SerializeField] private float animationStateTimeout = 0.5f;
        [SerializeField] private float fallbackAttackDuration = 0.4f;

        [Header("References")]
        public GameObject hitArea;
        public AudioSource swordSound;
        public float minDamage = 0.0f;
        public float maxDamage = 0.0f;

        private const string AttackParameter = "Attack";
        private const string AttackState = "Base Layer.Player_Attack 0";

        private Animator animator;
        private bool isAttacking;

        private void Awake()
        {
            animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Mouse0) && !isAttacking && animator != null)
            {
                StartCoroutine(AttackRoutine());
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            isAttacking = false;

            if (animator != null)
            {
                animator.SetBool(AttackParameter, false);
            }
        }

        private IEnumerator AttackRoutine()
        {
            isAttacking = true;
            animator.SetBool(AttackParameter, true);

            if (swordSound != null)
            {
                swordSound.Play();
            }

            StartCoroutine(SpawnHitAreaAfterDelay());
            yield return StartCoroutine(WaitForAttackAnimation());

            animator.SetBool(AttackParameter, false);

            // Let the Animator leave the attack state before accepting another click.
            yield return null;
            isAttacking = false;
        }

        private IEnumerator WaitForAttackAnimation()
        {
            float timeoutAt = Time.time + animationStateTimeout;

            while (!IsPlayingAttackAnimation() && Time.time < timeoutAt)
            {
                yield return null;
            }

            if (!IsPlayingAttackAnimation())
            {
                yield return new WaitForSeconds(fallbackAttackDuration);
                yield break;
            }

            while (IsPlayingAttackAnimation() && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                yield return null;
            }
        }

        private IEnumerator SpawnHitAreaAfterDelay()
        {
            yield return new WaitForSeconds(hitDelay);

            if (hitArea == null)
            {
                yield break;
            }

            GameObject hitAreaInstance = Instantiate(hitArea, transform.position, transform.rotation);
            TestProjectile projectile = hitAreaInstance.GetComponent<TestProjectile>();

            if (projectile != null)
            {
                projectile.damage = Random.Range(minDamage, maxDamage);
            }
        }

        private bool IsPlayingAttackAnimation()
        {
            return animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName(AttackState);
        }

        public void LevelUp()
        {
            minDamage += 10;
            maxDamage += 10;
        }
    }
}
