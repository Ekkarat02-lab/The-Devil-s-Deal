using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterMovement : MonoBehaviour
{
    public float speed = 0.8f;
    public float range = 3f;
    public float detectionRadius = 5f;
    [SerializeField] private float stopDistance = 0.5f;

    private static readonly int Speed = Animator.StringToHash("Speed");

    private Animator animator;
    private Rigidbody2D rigidbody2D;
    private Transform player;
    private Vector2 patrolCenter;
    private int patrolDirection = 1;

    private void Awake()
    {
        // Ranged enemies use AIBase. This component remains for simple patrol enemies.
        if (GetComponent<AIBase>() != null)
        {
            enabled = false;
            return;
        }

        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();
        patrolCenter = rigidbody2D.position;
    }

    private void FixedUpdate()
    {
        FindPlayerIfNeeded();

        if (player != null && ((Vector2)player.position - rigidbody2D.position).sqrMagnitude <= detectionRadius * detectionRadius)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    private void FindPlayerIfNeeded()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;
        }
    }

    private void ChasePlayer()
    {
        float deltaX = player.position.x - transform.position.x;

        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            StopMoving();
            return;
        }

        Move(Mathf.Sign(deltaX));
    }

    private void Patrol()
    {
        if (speed <= 0f || range <= 0f)
        {
            StopMoving();
            return;
        }

        if (rigidbody2D.position.x <= patrolCenter.x - range)
        {
            patrolDirection = 1;
        }
        else if (rigidbody2D.position.x >= patrolCenter.x + range)
        {
            patrolDirection = -1;
        }

        Move(patrolDirection);
    }

    private void Move(float direction)
    {
        rigidbody2D.velocity = new Vector2(direction * speed, rigidbody2D.velocity.y);
        Face(direction);
        SetAnimationSpeed(speed);
    }

    private void StopMoving()
    {
        rigidbody2D.velocity = new Vector2(0f, rigidbody2D.velocity.y);
        SetAnimationSpeed(0f);
    }

    private void Face(float direction)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (direction < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    private void SetAnimationSpeed(float value)
    {
        if (animator != null)
        {
            animator.SetFloat(Speed, value);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
