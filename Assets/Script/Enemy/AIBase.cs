using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class AIBase : MonoBehaviour, Script.Enemy.IDodger
{
    [Header("Detection")]
    public float detectionRadius = 15f;
    public float stopDistance = 2f;

    [Header("Movement")]
    public float moveSpeed = 3f;
    [SerializeField] private float patrolRange = 3f;
    [Tooltip("Layers the enemy can stand on; it turns back where these end")]
    [SerializeField] private LayerMask groundLayers = LedgeCheck.DefaultGround;

    [Header("Attack")]
    public GameObject bulletPrefab;
    public float shootInterval = 1f;
    [SerializeField] private float attackWindup = 0.1f;

    [Header("Animation")]
    [SerializeField] private string attackAnimationTrigger = "Attack";
    [SerializeField] private string speedAnimationParameter = "Speed";
    [Tooltip("The sprite is drawn facing left (Devil, BlackSlug), so it must be flipped the other way round")]
    [SerializeField] private bool artFacesLeft;

    protected Transform player;
    private Collider2D playerBody;

    private Animator animator;
    private bool hasSpeedParameter;
    private bool hasAttackParameter;
    private Rigidbody2D rigidbody2D;
    private Collider2D body;
    private Script.Enemy.EnemyRecieveDamage damage;
    private Vector2 patrolCenter;
    private int patrolDirection = 1;
    private bool isAttacking;
    private Coroutine attackRoutine;
    private bool retreated;
    private float retreatUntil;
    private float lastSeenX;
    private float searchUntil;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        damage = GetComponent<Script.Enemy.EnemyRecieveDamage>();
        patrolCenter = rigidbody2D.position;
    }

    protected virtual void Start()
    {
        // Setting a parameter the controller lacks logs a warning every physics step. Checked one by one:
        // Devil's controller has Attack but no Speed, and must still play its attack.
        if (animator != null)
        {
            hasSpeedParameter = System.Array.Exists(animator.parameters, p => p.name == speedAnimationParameter);
            hasAttackParameter = System.Array.Exists(animator.parameters, p => p.name == attackAnimationTrigger);
        }
    }

    protected virtual void FixedUpdate()
    {
        if (damage != null && damage.IsStaggered) return;

        FindPlayerIfNeeded();

        if (!PlayerDetected())
        {
            // Lost them: to where they were last seen, and wait there a moment, before it patrols again.
            float toSpot = lastSeenX - rigidbody2D.position.x;
            if (moveSpeed <= 0f || Time.time >= searchUntil) Patrol();
            else if (Mathf.Abs(toSpot) <= stopDistance || LedgeCheck.Blocked(body, toSpot, groundLayers)) { CancelAttack(); StopMoving(); }
            else { CancelAttack(); MoveHorizontally(toSpot > 0f ? 1 : -1); }
            return;
        }
        lastSeenX = player.position.x;
        searchUntil = Time.time + Script.Enemy.EnemyBrain.SearchTime;
        Script.Enemy.EnemyBrain.Engage(this, rigidbody2D.position.x - lastSeenX);

        // Horizontal check: full distance made the enemy jitter under a player standing above it.
        // moveSpeed 0 = stationary shooter (Devil): it attacks anywhere inside detectionRadius.
        // Player past a ledge: hold the edge and attack from there instead of walking off.
        float deltaX = player.position.x - rigidbody2D.position.x;

        // Badly hurt: backs off for a moment, then comes again.
        if (moveSpeed > 0f && Script.Enemy.EnemyBrain.StartsRetreat(damage, ref retreated)) retreatUntil = Time.time + Script.Enemy.EnemyBrain.RetreatTime;
        if (Time.time < retreatUntil)
        {
            CancelAttack();
            int away = deltaX > 0f ? -1 : 1;
            if (LedgeCheck.Blocked(body, away, groundLayers)) StopMoving();
            else MoveHorizontally(away);
            return;
        }

        if (moveSpeed > 0f && HorizontalGapToPlayer() > stopDistance && !Script.World.CameraRoom.DoorAhead(body.bounds.center, deltaX) &&
            (!LedgeCheck.AtLedge(body, deltaX, groundLayers) || Script.Enemy.EnemyBrain.CanDropTo(body, deltaX, player)))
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
        playerBody = null;
        if (playerObject != null)
        {
            foreach (Collider2D part in playerObject.GetComponents<Collider2D>())
            {
                if (part.enabled && !part.isTrigger)
                {
                    playerBody = part;
                    break;
                }
            }
        }
    }

    // Edge to edge, not centre to centre: redblade is ~7 wide plus a solid sword box ("Damge") reaching ~8 units
    // in front, so it bumped into the player long before the centres got within stopDistance (2), kept walking
    // into them and never attacked.
    private float HorizontalGapToPlayer()
    {
        float playerX = playerBody != null ? playerBody.bounds.center.x : player.position.x;
        float playerHalfWidth = playerBody != null ? playerBody.bounds.extents.x : 0f;
        Bounds own = SolidBounds();
        return Mathf.Abs(playerX - own.center.x) - own.extents.x - playerHalfWidth;
    }

    private readonly System.Collections.Generic.List<Collider2D> attachedColliders = new System.Collections.Generic.List<Collider2D>();

    // All solid colliders on this enemy's body together, child boxes such as redblade's sword included.
    protected Bounds SolidBounds()
    {
        rigidbody2D.GetAttachedColliders(attachedColliders);
        bool found = false;
        Bounds bounds = new Bounds(rigidbody2D.position, Vector3.zero);
        foreach (Collider2D part in attachedColliders)
        {
            if (!part.enabled || part.isTrigger)
            {
                continue;
            }

            if (found) bounds.Encapsulate(part.bounds);
            else bounds = part.bounds;
            found = true;
        }
        return bounds;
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

        MoveHorizontally(patrolDirection);
    }

    // Jumps back from a slash; the next steps leave the jump alone. Not the ones that stand still (Devil).
    public bool Dodge(float away)
    {
        if (moveSpeed <= 0f || Mathf.Abs(rigidbody2D.linearVelocity.y) > 0.5f || LedgeCheck.Blocked(body, away, groundLayers)) return false;
        CancelAttack();
        rigidbody2D.linearVelocity = new Vector2(away * 10f, 7f);
        Face(-away);
        Script.Enemy.EnemyFx.Burst(GetComponentInChildren<SpriteRenderer>(), new Vector2(body.bounds.center.x, body.bounds.min.y), Script.Enemy.EnemyFx.Dust, 12, 4f, 0.4f, 1f);
        if (damage != null) damage.Dodged(0.35f);
        return true;
    }

    private void MoveTowards(Vector2 target)
    {
        float directionX = Mathf.Sign(target.x - rigidbody2D.position.x);
        float pace = Script.Enemy.EnemyBrain.PlayerHealing ? Script.Enemy.EnemyBrain.HealRush : 1f;
        rigidbody2D.linearVelocity = new Vector2(directionX * moveSpeed * pace, rigidbody2D.linearVelocity.y);
        Face(directionX);
        SetAnimation(moveSpeed, false);
    }

    private void MoveHorizontally(int direction)
    {
        rigidbody2D.linearVelocity = new Vector2(direction * moveSpeed, rigidbody2D.linearVelocity.y);
        Face(direction);
        SetAnimation(moveSpeed, false);
    }

    private void StopMoving()
    {
        rigidbody2D.linearVelocity = new Vector2(0f, rigidbody2D.linearVelocity.y);
        SetAnimation(0f, isAttacking);
    }

    private void Face(float directionX)
    {
        if (Mathf.Abs(directionX) < 0.01f)
        {
            return;
        }

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (directionX < 0f != artFacesLeft ? -1f : 1f);
        transform.localScale = scale;
    }

    private IEnumerator AttackLoop()
    {
        isAttacking = true;
        SetAnimation(0f, true);

        yield return new WaitForSeconds(attackWindup);

        if (PlayerDetected())
        {
            SpawnProjectile();
        }

        yield return new WaitForSeconds(Mathf.Max(0f, shootInterval - attackWindup));

        // The next FixedUpdate sets the animation: clearing it here dropped out of the attack between two swings.
        isAttacking = false;
        attackRoutine = null;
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

    // A dead player is deactivated, not destroyed, so null alone kept enemies attacking the body.
    private bool PlayerDetected()
    {
        return player != null && player.gameObject.activeInHierarchy && !Script.World.SafeZone.PlayerInside
            && (((Vector2)player.position - rigidbody2D.position).sqrMagnitude <= detectionRadius * detectionRadius || PlayerInReach() ||
                moveSpeed > 0f && (Script.Enemy.EnemyBrain.Alerted(rigidbody2D.position) || Time.time < retreatUntil + Script.Enemy.EnemyBrain.ComeBackTime ||
                    Script.Enemy.EnemyBrain.SeesHealing(body.bounds.center, playerBody)));
    }

    // detectionRadius is measured from the centre, but redblade's sword tip is further out than that
    // (Level_5: radius 7.8, reach ~8): it pushed the player along without ever noticing them.
    private bool PlayerInReach()
    {
        if (playerBody == null || HorizontalGapToPlayer() > stopDistance)
        {
            return false;
        }

        Bounds own = SolidBounds();
        return playerBody.bounds.min.y <= own.max.y && playerBody.bounds.max.y >= own.min.y;
    }

    private void SetAnimation(float speed, bool attacking)
    {
        if (hasSpeedParameter) animator.SetFloat(speedAnimationParameter, speed);
        if (hasAttackParameter) animator.SetBool(attackAnimationTrigger, attacking);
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
