using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterMovement : MonoBehaviour, Script.Enemy.IDodger
{
    public float speed = 0.8f;
    public float range = 3f;
    public float detectionRadius = 5f;
    [SerializeField] private float stopDistance = 0.5f;
    [Tooltip("Layers the enemy can stand on; it turns back where these end")]
    [SerializeField] private LayerMask groundLayers = LedgeCheck.DefaultGround;

    [Tooltip("The sprite is drawn facing left (Devil, BlackSlug), so it must be flipped the other way round")]
    [SerializeField] private bool artFacesLeft;

    private static readonly int Speed = Animator.StringToHash("Speed");

    private Animator animator;
    private Rigidbody2D rigidbody2D;
    private Collider2D body;
    private Script.Enemy.EnemyRecieveDamage damage;
    private Transform player;
    private Collider2D playerBody;
    private Vector2 patrolCenter;
    private int patrolDirection = 1;
    private bool retreated;
    private float retreatUntil;
    private float lastSeenX;
    private float searchUntil;

    // Ranged enemies use AIBase. This component remains for simple patrol enemies.
    // OnEnable, not Awake: ticking it on later made it run without its references and fight AIBase for control.
    private void OnEnable()
    {
        if (GetComponent<AIBase>() != null) enabled = false;
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        damage = GetComponent<Script.Enemy.EnemyRecieveDamage>();
        patrolCenter = rigidbody2D.position;
    }

    private void Start()
    {
        // BlackSlug's controller has no "Speed" param: SetFloat would log a warning every physics step.
        if (animator != null && !System.Array.Exists(animator.parameters, p => p.nameHash == Speed))
        {
            animator = null;
        }
    }

    private void FixedUpdate()
    {
        if (damage != null && damage.IsStaggered) return;

        FindPlayerIfNeeded();

        if (player != null && player.gameObject.activeInHierarchy && !Script.World.SafeZone.PlayerInside && (((Vector2)player.position - rigidbody2D.position).sqrMagnitude <= detectionRadius * detectionRadius ||
            Script.Enemy.EnemyBrain.Alerted(rigidbody2D.position) || Time.time < retreatUntil + Script.Enemy.EnemyBrain.ComeBackTime ||
            Script.Enemy.EnemyBrain.SeesHealing(body.bounds.center, playerBody)))
        {
            lastSeenX = player.position.x;
            searchUntil = Time.time + Script.Enemy.EnemyBrain.SearchTime;
            Script.Enemy.EnemyBrain.Engage(this, rigidbody2D.position.x - lastSeenX);
            ChasePlayer();
        }
        else if (Time.time < searchUntil)
        {
            // Lost them: to where they were last seen, and wait there a moment.
            float toSpot = lastSeenX - rigidbody2D.position.x;
            if (Mathf.Abs(toSpot) <= stopDistance || LedgeCheck.Blocked(body, toSpot, groundLayers)) StopMoving();
            else Move(Mathf.Sign(toSpot));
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
            playerBody = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        }
    }

    private void ChasePlayer()
    {
        float deltaX = player.position.x - transform.position.x;

        // Badly hurt: backs off for a moment, then comes again.
        if (Script.Enemy.EnemyBrain.StartsRetreat(damage, ref retreated)) retreatUntil = Time.time + Script.Enemy.EnemyBrain.RetreatTime;
        if (Time.time < retreatUntil)
        {
            if (LedgeCheck.Blocked(body, -deltaX, groundLayers)) StopMoving();
            else Move(-Mathf.Sign(deltaX));
            return;
        }

        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            StopMoving();
            return;
        }

        // Player is past the edge: wait at the ledge, facing them, unless they are below with floor to land on.
        // Nor up to a doorway (CameraRoom.DoorAhead).
        if (Script.World.CameraRoom.DoorAhead(body.bounds.center, deltaX) ||
            LedgeCheck.AtLedge(body, deltaX, groundLayers) && !Script.Enemy.EnemyBrain.CanDropTo(body, deltaX, player))
        {
            StopMoving();
            Face(deltaX);
            return;
        }

        Move(Mathf.Sign(deltaX), Script.Enemy.EnemyBrain.PlayerHealing ? Script.Enemy.EnemyBrain.HealRush : 1f);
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

        if (LedgeCheck.Blocked(body, patrolDirection, groundLayers))
        {
            // Nowhere to go either way: stand still instead of flipping every physics step.
            if (LedgeCheck.Blocked(body, -patrolDirection, groundLayers))
            {
                StopMoving();
                return;
            }
            patrolDirection = -patrolDirection;
        }

        Move(patrolDirection);
    }

    // Jumps back from a slash; the next steps leave the jump alone.
    public bool Dodge(float away)
    {
        if (Mathf.Abs(rigidbody2D.linearVelocity.y) > 0.5f || LedgeCheck.Blocked(body, away, groundLayers)) return false;
        rigidbody2D.linearVelocity = new Vector2(away * 10f, 7f);
        Face(-away);
        Script.Enemy.EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), new Vector2(body.bounds.center.x, body.bounds.min.y), Script.Enemy.EnemyFx.Dust, 12, 4f, 0.4f, 1f);
        if (damage != null) damage.Dodged(0.35f);
        return true;
    }

    private void Move(float direction, float pace = 1f)
    {
        rigidbody2D.linearVelocity = new Vector2(direction * speed * pace, rigidbody2D.linearVelocity.y);
        Face(direction);
        SetAnimationSpeed(speed);
    }

    private void StopMoving()
    {
        rigidbody2D.linearVelocity = new Vector2(0f, rigidbody2D.linearVelocity.y);
        SetAnimationSpeed(0f);
    }

    private void Face(float direction)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (direction < 0f != artFacesLeft ? -1f : 1f);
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
