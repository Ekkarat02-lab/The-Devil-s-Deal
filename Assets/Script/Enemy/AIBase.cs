using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class AIBase : MonoBehaviour
{
    [Header("Detection")]
    public float detectionRadius = 15f;
    public float stopDistance = 2f;

    [Header("Movement")]
    public float moveSpeed = 3f;
    [SerializeField] private float patrolRange = 3f;

    [Header("Attack")]
    public GameObject bulletPrefab;
    public float shootInterval = 1f;
    [SerializeField] private float attackWindup = 0.1f;

    [Header("Animation")]
    [SerializeField] private string attackAnimationTrigger = "Attack";
    [SerializeField] private string speedAnimationParameter = "Speed";

    protected Transform player;

    private Animator animator;
    private Rigidbody2D rigidbody2D;
    private Vector2 patrolCenter;
    private int patrolDirection = 1;
    private bool isAttacking;
    private Coroutine attackRoutine;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();
        patrolCenter = rigidbody2D.position;
    }

    protected virtual void FixedUpdate()
    {
        FindPlayerIfNeeded();

        if (player == null || SqrDistanceToPlayer() > detectionRadius * detectionRadius)
        {
            Patrol();
            return;
        }

        float distanceToPlayer = Mathf.Sqrt(SqrDistanceToPlayer());

        if (distanceToPlayer > stopDistance)
        {
            MoveTowards(player.position);
            return;
        }

        StopMoving();
        Face(player.position.x - transform.position.x);

        if (attackRoutine == null)
        {
            attackRoutine = StartCoroutine(AttackLoop());
        }
    }

    protected virtual void OnDisable()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        isAttacking = false;
        SetAnimation(0f, false);
    }

    private void FindPlayerIfNeeded()
    {
        if (player != null)
        {
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
    }

    private void Patrol()
    {
        CancelAttack();

        if (moveSpeed <= 0f || patrolRange <= 0f)
        {
            StopMoving();
            return;
        }

        float leftLimit = patrolCenter.x - patrolRange;
        float rightLimit = patrolCenter.x + patrolRange;

        if (rigidbody2D.position.x <= leftLimit)
        {
            patrolDirection = 1;
        }
        else if (rigidbody2D.position.x >= rightLimit)
        {
            patrolDirection = -1;
        }

        MoveHorizontally(patrolDirection);
    }

    private void MoveTowards(Vector2 target)
    {
        float directionX = Mathf.Sign(target.x - rigidbody2D.position.x);
        rigidbody2D.velocity = new Vector2(directionX * moveSpeed, rigidbody2D.velocity.y);
        Face(directionX);
        SetAnimation(moveSpeed, false);
    }

    private void MoveHorizontally(int direction)
    {
        rigidbody2D.velocity = new Vector2(direction * moveSpeed, rigidbody2D.velocity.y);
        Face(direction);
        SetAnimation(moveSpeed, false);
    }

    private void StopMoving()
    {
        rigidbody2D.velocity = new Vector2(0f, rigidbody2D.velocity.y);
        SetAnimation(0f, isAttacking);
    }

    private void Face(float directionX)
    {
        if (Mathf.Abs(directionX) < 0.01f)
        {
            return;
        }

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (directionX < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    private IEnumerator AttackLoop()
    {
        isAttacking = true;
        SetAnimation(0f, true);

        yield return new WaitForSeconds(attackWindup);

        if (player != null && SqrDistanceToPlayer() <= stopDistance * stopDistance)
        {
            SpawnProjectile();
        }

        yield return new WaitForSeconds(Mathf.Max(0f, shootInterval - attackWindup));

        isAttacking = false;
        attackRoutine = null;
        SetAnimation(0f, false);
    }

    private void CancelAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        isAttacking = false;
    }

    private float SqrDistanceToPlayer()
    {
        return ((Vector2)player.position - rigidbody2D.position).sqrMagnitude;
    }

    private void SetAnimation(float speed, bool attacking)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat(speedAnimationParameter, speed);
        animator.SetBool(attackAnimationTrigger, attacking);
    }

    protected abstract void SpawnProjectile();

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying ? patrolCenter : (Vector2)transform.position, patrolRange);
    }
}
