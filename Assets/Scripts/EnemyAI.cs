#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;                  // Assign in Inspector
    public NavMeshAgent agent;

    [Header("Patrol")]
    public Transform[] patrolPoints;
    private int currentPatrolIndex = 0;
    public float patrolSpeed = 1.5f;

    [Header("Detection")]
    public float sightRange = 15f;
    [Range(0, 180)] public float sightAngle = 70f;
    public float hearingRange = 10f;
    public LayerMask obstacleMask;            // Should NOT include player layer
    public LayerMask playerMask;              // MUST be set to player's layer

    [Header("Chase")]
    public float chaseSpeed = 3.5f;

    [Header("Attack")]
    [Tooltip("Sphere radius around the enemy used to find the player for applying damage.")]
    public float attackRadius = 1.25f;

    [Tooltip("How close the agent tries to get before attacking. Should usually be a bit bigger than attackRadius.")]
    public float attackStopDistance = 1.6f;

    public float attackCooldown = 1.5f;
    public int damageAmount = 10;

    [Tooltip("If true, enemy will only deal damage when it has line of sight to the player.")]
    public bool requireLineOfSightForAttack = false;

    [Tooltip("If true, damage is applied only via animation event Enemy_DoDamage(). If false, applies instantly when attack triggers (plus animation event will still work).")]
    public bool damageOnlyViaAnimationEvent = false;

    [Header("Search")]
    public float searchDuration = 10f;

    [Header("Detection Delay")]
    public float detectionDelay = 3f; // seconds before enemy starts detecting player
    private float detectionTimer = 0f;
    private bool detectionEnabled = false;

    [Header("Debug")]
    public bool debugLogs = false;

    [HideInInspector] public bool playerInSight;
    [HideInInspector] public bool playerInHearingRange;
    [HideInInspector] public bool isChasing;
    [HideInInspector] public bool isSearching;

    private Vector3 lastKnownPlayerPos;

    private float attackTimer;
    private float searchTimer;

    private Animator animator;
    private PlayerHealth playerHealth;

    private static readonly int AnimIsWalking = Animator.StringToHash("isWalking");
    private static readonly int AnimIsRunning = Animator.StringToHash("isRunning");
    private static readonly int AnimAttack = Animator.StringToHash("attack");

    void Start()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (!player)
        {
            Debug.LogError("[EnemyAI] Player not assigned.");
            enabled = false;
            return;
        }

        // Robust health lookup: player object, parents, children.
        playerHealth = player.GetComponent<PlayerHealth>();
        if (!playerHealth) playerHealth = player.GetComponentInParent<PlayerHealth>();
        if (!playerHealth) playerHealth = player.GetComponentInChildren<PlayerHealth>();

        if (!playerHealth)
            Debug.LogError("[EnemyAI] PlayerHealth not found on player (or parent/children). Damage cannot be applied.");

        agent.speed = patrolSpeed;
        agent.autoBraking = false;

        // This makes the agent not try to stand inside the player to be "close enough"
        agent.stoppingDistance = Mathf.Max(0.05f, attackStopDistance);

        if (patrolPoints == null || patrolPoints.Length == 0)
            Debug.LogWarning("[EnemyAI] No patrol points assigned.");

        GoToNextPatrolPoint();
    }

    void Update()
    {
        if (!player) return;

        // Handle detection delay timer
        if (!detectionEnabled)
        {
            detectionTimer += Time.deltaTime;
            if (detectionTimer >= detectionDelay)
            {
                detectionEnabled = true;
                if (debugLogs) Debug.Log("[EnemyAI] Detection enabled after delay.");
            }
            else
            {
                // Before detection is enabled, just patrol
                Patrol();
                return;
            }
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer < 0f) attackTimer = 0f;

        DetectPlayer();

        if (playerInSight || playerInHearingRange)
        {
            lastKnownPlayerPos = player.position;
            isChasing = true;
            isSearching = false;
            searchTimer = 0f;

            ChasePlayer();
            TryAttack(); // attempt attack while chasing
        }
        else if (isChasing)
        {
            if (!isSearching)
            {
                isSearching = true;
                searchTimer = 0f;
                agent.SetDestination(lastKnownPlayerPos);
                if (debugLogs) Debug.Log("[EnemyAI] Player lost. Searching last known position.");
            }

            SearchForPlayer();
        }
        else
        {
            Patrol();
        }
    }

    void DetectPlayer()
    {
        playerInSight = false;
        playerInHearingRange = false;

        Vector3 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        // Sight
        if (distance <= sightRange)
        {
            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            if (angle <= sightAngle)
            {
                Vector3 origin = transform.position + Vector3.up * 1.6f;
                Vector3 target = player.position + Vector3.up * 1.0f;
                Vector3 dir = target - origin;
                float dist = dir.magnitude;

                bool blocked = Physics.Raycast(origin, dir.normalized, dist, obstacleMask, QueryTriggerInteraction.Ignore);

#if UNITY_EDITOR
                Debug.DrawRay(origin, dir.normalized * dist, blocked ? Color.red : Color.green);
#endif

                if (!blocked)
                    playerInSight = true;
            }
        }

        // Hearing (simple)
        if (distance <= hearingRange)
            playerInHearingRange = true;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        agent.speed = patrolSpeed;
        agent.stoppingDistance = 0.05f;

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
            GoToNextPatrolPoint();

        if (animator)
        {
            animator.SetBool(AnimIsWalking, true);
            animator.SetBool(AnimIsRunning, false);
        }
    }

    void GoToNextPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        agent.destination = patrolPoints[currentPatrolIndex].position;
        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
    }

    void ChasePlayer()
    {
        agent.speed = chaseSpeed;
        agent.stoppingDistance = Mathf.Max(0.05f, attackStopDistance);
        agent.SetDestination(player.position);

        if (animator)
        {
            animator.SetBool(AnimIsRunning, true);
            animator.SetBool(AnimIsWalking, false);
        }
    }

    void SearchForPlayer()
    {
        searchTimer += Time.deltaTime;

        if (animator)
        {
            animator.SetBool(AnimIsRunning, false);
            animator.SetBool(AnimIsWalking, true);
        }

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            if (searchTimer >= searchDuration)
            {
                isChasing = false;
                isSearching = false;
                GoToNextPatrolPoint();
            }
        }
    }

    void TryAttack()
    {
        if (attackTimer > 0f) return;
        if (!agent) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, attackRadius, playerMask, QueryTriggerInteraction.Ignore);
        if (hits == null || hits.Length == 0) return;

        if (requireLineOfSightForAttack)
        {
            if (!HasLineOfSightToPlayer()) return;
        }

        Attack();
    }

    bool HasLineOfSightToPlayer()
    {
        Vector3 origin = transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * 1.0f;
        Vector3 dir = target - origin;
        float dist = dir.magnitude;

        bool blocked = Physics.Raycast(origin, dir.normalized, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    void Attack()
    {
        attackTimer = attackCooldown;

        if (agent)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        FacePlayer(12f);

        if (animator) animator.SetTrigger(AnimAttack);

        if (debugLogs) Debug.Log($"[EnemyAI] Attack triggered. cooldown={attackCooldown}");

        if (!damageOnlyViaAnimationEvent)
        {
            DoDamage();
        }

        Invoke(nameof(ResumeAfterAttack), 0.25f);
    }

    void ResumeAfterAttack()
    {
        if (agent) agent.isStopped = false;
    }

    void FacePlayer(float turnSpeed)
    {
        Vector3 dir = (player.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
    }

    public void DoDamage()
    {
        if (!playerHealth) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, attackRadius, playerMask, QueryTriggerInteraction.Ignore);
        if (hits == null || hits.Length == 0)
        {
            if (debugLogs) Debug.Log("[EnemyAI] DoDamage: player not in attack radius at damage time.");
            return;
        }

        if (requireLineOfSightForAttack && !HasLineOfSightToPlayer())
        {
            if (debugLogs) Debug.Log("[EnemyAI] DoDamage: blocked line of sight.");
            return;
        }

        playerHealth.TakeDamage(damageAmount);
        if (debugLogs) Debug.Log($"[EnemyAI] DoDamage: Applied {damageAmount} damage.");
    }

    void OnDrawGizmos()
    {
        if (player == null) return;

        Vector3 origin = transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * 1.0f;
        Vector3 dir = target - origin;
        float dist = dir.magnitude;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, hearingRange);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, attackRadius);

        Vector3 leftBoundary = Quaternion.Euler(0, -sightAngle, 0) * transform.forward * sightRange;
        Vector3 rightBoundary = Quaternion.Euler(0, sightAngle, 0) * transform.forward * sightRange;

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + leftBoundary);
        Gizmos.DrawLine(origin, origin + rightBoundary);

        bool blocked = Physics.Raycast(origin, dir.normalized, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        Gizmos.color = blocked ? Color.red : Color.green;
        Gizmos.DrawLine(origin, origin + dir.normalized * dist);

        Gizmos.color = Color.white;
        Gizmos.DrawLine(transform.position, player.position);

#if UNITY_EDITOR
        Handles.color = Color.white;
        Vector3 labelPos = transform.position + Vector3.up * 3f;
        string label = $"InSight: {playerInSight}\nInHearing: {playerInHearingRange}\nChasing: {isChasing}";
        Handles.Label(labelPos, label);
#endif
    }
}

