using UnityEngine;
using UnityEngine.AI;
using StealthShooter.Systems;

namespace StealthShooter.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        public StateMachine AiStateMachine { get; private set; }
        public NavMeshAgent Agent { get; private set; }
        public PlayerMovement PlayerMovement { get; private set; }

        [Header("AI Settings")]
        public Transform[] waypoints;
        public Transform player;
        public Transform eyePoint;
        public float detectionRadius = 8f;
        [Range(30f, 180f)] public float viewAngle = 110f;
        public LayerMask obstacleMask;
        public float rotateSpeed = 10f;
        public float repathInterval = 0.15f;
        public float loseTargetDuration = 2.5f;

        [Header("Movement Speeds")]
        public float patrolSpeed = 1.6f;
        public float chaseSpeed = 4.0f;

        [Header("Attack Settings")]
        public float attackRange = 2f;
        public float attackDamage = 15f;
        public float attackCooldown = 1.2f;

        public PatrolState PatrolState { get; private set; }
        public ChaseState ChaseState { get; private set; }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (Agent == null)
            {
                Agent = GetComponent<NavMeshAgent>();
            }

            if (AiStateMachine == null)
            {
                AiStateMachine = new StateMachine();
            }

            if (player == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    player = playerObj.transform;
                }
            }

            if (player != null && PlayerMovement == null)
            {
                PlayerMovement = player.GetComponent<PlayerMovement>();
            }

            if (eyePoint == null)
            {
                eyePoint = transform;
            }

            if (PatrolState == null)
            {
                PatrolState = new PatrolState(this);
            }

            if (ChaseState == null)
            {
                ChaseState = new ChaseState(this);
            }
        }

        private void Start()
        {
            EnsureInitialized();
            if (AiStateMachine.CurrentState == null)
            {
                AiStateMachine.Initialize(PatrolState);
            }
        }

        private void Update()
        {
            if (AiStateMachine == null)
            {
                EnsureInitialized();
            }

            if (AiStateMachine.CurrentState == null && PatrolState != null)
            {
                AiStateMachine.Initialize(PatrolState);
            }

            AiStateMachine?.Update();
        }

        public void HearNoise(Vector3 noisePosition)
        {
            EnsureInitialized();

            if (Agent == null || !Agent.isActiveAndEnabled || !Agent.isOnNavMesh)
                return;

            if (AiStateMachine.CurrentState != ChaseState)
            {
                AiStateMachine.ChangeState(ChaseState);
            }

            Agent.speed = chaseSpeed;
            Agent.isStopped = false;
            Agent.SetDestination(noisePosition);
        }

        public bool CanDetectPlayer()
        {
            if (player == null) return false;

            float effectiveRadius = PlayerMovement != null
                ? PlayerMovement.EffectiveDetectionRadius
                : detectionRadius;

            Vector3 origin = eyePoint != null ? eyePoint.position : transform.position;
            Vector3 targetPoint = player.position + Vector3.up * 1.0f;
            Vector3 toTarget = targetPoint - origin;
            float distance = toTarget.magnitude;

            if (distance > effectiveRadius)
                return false;

            if (obstacleMask.value != 0 && distance > 0.01f)
            {
                if (Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, distance, obstacleMask))
                {
                    if (hit.transform != player && !hit.transform.IsChildOf(player))
                    {
                        return false;
                    }
                }
            }

            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            Vector3 dirFlat = new Vector3(toTarget.x, 0f, toTarget.z);

            if (forwardFlat.sqrMagnitude > 0.001f && dirFlat.sqrMagnitude > 0.001f)
            {
                float angle = Vector3.Angle(forwardFlat.normalized, dirFlat.normalized);
                if (angle > viewAngle * 0.5f)
                {
                    bool isJumping = PlayerMovement != null && PlayerMovement.IsJumpingNoise;
                    bool isNormalWalking = PlayerMovement != null && PlayerMovement.IsMoving && !PlayerMovement.IsCrouching;

                    if (!isJumping && !isNormalWalking)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            if (Agent != null && Agent.stoppingDistance > 0f)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, Agent.stoppingDistance);
            }
        }
    }

    // --- TRẠNG THÁI 1: ĐI TUẦN (PATROL) ---
    public class PatrolState : IState
    {
        private readonly EnemyAI ai;
        private int currentWaypointIndex;

        public PatrolState(EnemyAI enemyAI) => ai = enemyAI;

        public void Enter()
        {
            if (ai == null) return;

            if (ai.Agent != null && ai.Agent.isOnNavMesh)
            {
                ai.Agent.speed = ai.patrolSpeed;
                ai.Agent.isStopped = false;
                ai.Agent.velocity = Vector3.zero;
            }

            SetDestinationToWaypoint(currentWaypointIndex);
        }

        public void Execute()
        {
            if (ai == null || ai.AiStateMachine == null) return;

            if (ai.CanDetectPlayer())
            {
                ai.AiStateMachine.ChangeState(ai.ChaseState);
                return;
            }

            if (ai.waypoints == null || ai.waypoints.Length == 0 || ai.Agent == null || !ai.Agent.isOnNavMesh)
                return;

            float arriveThreshold = Mathf.Max(ai.Agent.stoppingDistance + 0.5f, 1.5f);

            if (!ai.Agent.pathPending && (!ai.Agent.hasPath || ai.Agent.remainingDistance <= arriveThreshold))
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % ai.waypoints.Length;
                SetDestinationToWaypoint(currentWaypointIndex);
            }
        }

        public void Exit() { }

        private void SetDestinationToWaypoint(int index)
        {
            if (ai == null || ai.waypoints == null || ai.waypoints.Length == 0 || ai.Agent == null || !ai.Agent.isOnNavMesh)
                return;

            for (int i = 0; i < ai.waypoints.Length; i++)
            {
                int checkIndex = (index + i) % ai.waypoints.Length;
                Transform target = ai.waypoints[checkIndex];
                if (target != null)
                {
                    currentWaypointIndex = checkIndex;
                    ai.Agent.speed = ai.patrolSpeed;
                    ai.Agent.isStopped = false;
                    ai.Agent.SetDestination(target.position);
                    return;
                }
            }
        }
    }

    // --- TRẠNG THÁI 2: ĐUỔI BẮT (CHASE) ---
    public class ChaseState : IState
    {
        private readonly EnemyAI ai;
        private float repathTimer;
        private float loseTargetTimer;
        private float attackTimer;

        public ChaseState(EnemyAI enemyAI) => ai = enemyAI;

        public void Enter()
        {
            if (ai == null) return;

            repathTimer = 0f;
            loseTargetTimer = ai.loseTargetDuration;
            attackTimer = 0.25f;

            if (ai.Agent != null && ai.Agent.isOnNavMesh)
            {
                ai.Agent.speed = ai.chaseSpeed;
                ai.Agent.isStopped = false;
            }
        }

        public void Execute()
        {
            if (ai == null || ai.AiStateMachine == null || ai.player == null || ai.Agent == null || !ai.Agent.isOnNavMesh)
                return;

            bool seesPlayer = ai.CanDetectPlayer();
            if (seesPlayer)
            {
                loseTargetTimer = ai.loseTargetDuration;
            }
            else
            {
                loseTargetTimer -= Time.deltaTime;
                if (loseTargetTimer <= 0f)
                {
                    ai.AiStateMachine.ChangeState(ai.PatrolState);
                    return;
                }
            }

            float distanceToPlayer = Vector3.Distance(ai.transform.position, ai.player.position);

            attackTimer -= Time.deltaTime;
            if (seesPlayer && distanceToPlayer <= ai.attackRange && attackTimer <= 0f)
            {
                attackTimer = ai.attackCooldown;
                AudioManager.Instance?.PlayZombieAttack();
                Health playerHealth = ai.player.GetComponentInParent<Health>();
                if (playerHealth != null && !playerHealth.IsDead)
                {
                    playerHealth.TakeDamage(ai.attackDamage);
                }
            }

            if (distanceToPlayer <= ai.Agent.stoppingDistance)
            {
                ai.Agent.isStopped = true;
                ai.Agent.velocity = Vector3.zero;

                Vector3 lookDir = ai.player.position - ai.transform.position;
                lookDir.y = 0f;

                if (lookDir.sqrMagnitude > 0.001f)
                {
                    ai.transform.rotation = Quaternion.Slerp(
                        ai.transform.rotation,
                        Quaternion.LookRotation(lookDir),
                        Time.deltaTime * ai.rotateSpeed
                    );
                }
            }
            else
            {
                ai.Agent.speed = ai.chaseSpeed;
                ai.Agent.isStopped = false;
                repathTimer -= Time.deltaTime;
                if (repathTimer <= 0f)
                {
                    repathTimer = ai.repathInterval;
                    ai.Agent.SetDestination(ai.player.position);
                }
            }
        }

        public void Exit()
        {
            if (ai == null) return;

            if (ai.Agent != null && ai.Agent.isOnNavMesh)
            {
                ai.Agent.speed = ai.patrolSpeed;
                ai.Agent.isStopped = false;
                ai.Agent.velocity = Vector3.zero;
            }
        }
    }
}
