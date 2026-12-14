using System;
using SheruBhai.Core;
using UnityEngine;
using UnityEngine.AI;

namespace SheruBhai.NPC
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class NpcController : MonoBehaviour
    {
        [SerializeField] private NpcDefinition definition;

        private NavMeshAgent agent;
        private CapsuleCollider capsule;
        private NpcVisual visual;
        private GameManager game;
        private Transform conversationTarget;
        private NpcScheduleSlot activeSlot;
        private Vector3 currentDestination;
        private float stateTimer, lookPhase, repathTimer, aiLodAccumulator;
        private int behaviorCycle;
        private bool initialized;

        public NpcDefinition Definition => definition;
        public NavMeshAgent Agent => agent;
        public NpcBehaviorState Behavior { get; private set; } = NpcBehaviorState.Idle;
        public string CurrentActivity => activeSlot != null ? activeSlot.activityLabel : "Idle";
        public bool IsTalking => Behavior == NpcBehaviorState.Talking;
        public float CurrentLookYaw { get; private set; }

        public void Initialize(NpcDefinition def)
        {
            definition = def ?? throw new ArgumentNullException(nameof(def));
            definition.Validate();
            SetupComponents();
        }

        private void Awake()
        {
            if (definition != null) SetupComponents();
        }

        private void SetupComponents()
        {
            if (initialized) return;
            definition.Validate();

            capsule = GetComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 1.9f;
            capsule.radius = 0.32f;

            agent = GetComponent<NavMeshAgent>();
            agent.speed = definition.walkSpeed;
            agent.angularSpeed = 240f;
            agent.acceleration = 6f;
            agent.stoppingDistance = 0.45f;
            agent.radius = 0.35f;
            agent.height = 1.9f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

            visual = GetComponentInChildren<NpcVisual>();
            if (visual == null)
            {
                var visualObj = new GameObject(definition.npcName + " visual");
                visualObj.transform.SetParent(transform, false);
                visual = visualObj.AddComponent<NpcVisual>();
            }
            visual.Build(definition);

            var interactable = GetComponent<NpcInteractable>();
            if (interactable == null) interactable = gameObject.AddComponent<NpcInteractable>();
            interactable.Bind(this);

            game = GameManager.Instance;
            float hour = game != null ? game.World.Hour : 8f;
            activeSlot = NpcSchedule.ResolveSlot(definition.schedule, hour);
            Vector3 startPos = activeSlot != null ? activeSlot.position : transform.position;
            if (NavMesh.SamplePosition(startPos, out var hit, 6f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                transform.position = startPos;

            currentDestination = transform.position;
            stateTimer = 2.5f;
            initialized = true;
        }

        public void BeginConversation(Transform listener)
        {
            conversationTarget = listener;
            Behavior = NpcBehaviorState.Talking;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        }

        public void EndConversation()
        {
            conversationTarget = null;
            Behavior = NpcBehaviorState.Standing;
            stateTimer = 2f;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
        }

        private void Update()
        {
            if (!initialized) return;
            if (game == null) game = GameManager.Instance;
            if (game != null && game.State != GameState.Playing)
            {
                if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
                return;
            }

            // Distance-aware AI & animation LOD to reduce mobile CPU overhead for distant settlements.
            float step = Time.deltaTime;
            if (Behavior != NpcBehaviorState.Talking && game != null && game.Players.Current != null)
            {
                Transform focus = game.Players.ActiveVehicle != null ? game.Players.ActiveVehicle.transform : game.Players.Current;
                float sqrDist = (focus.position - transform.position).sqrMagnitude;
                float interval = sqrDist > 85f * 85f ? 0.25f : sqrDist > 35f * 35f ? 0.10f : 0f;
                if (interval > 0f)
                {
                    aiLodAccumulator += step;
                    if (aiLodAccumulator < interval) return;
                    step = aiLodAccumulator;
                    aiLodAccumulator = 0f;
                    TickAi(step, game.World.Hour, animateVisual: sqrDist <= 85f * 85f);
                    return;
                }
            }
            aiLodAccumulator = 0f;
            TickAi(step, game != null ? game.World.Hour : 8f, animateVisual: true);
        }

        public void TickAi(float dt, float hour) => TickAi(dt, hour, true);

        public void TickAi(float dt, float hour, bool animateVisual)
        {
            if (!initialized || dt <= 0f) return;

            if (Behavior == NpcBehaviorState.Talking)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                if (conversationTarget != null) FaceDirection(conversationTarget.position - transform.position, dt);
                CurrentLookYaw = 0f;
                visual?.Animate(Behavior, 0f, 0f, dt);
                return;
            }

            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out var snapped, 6f, NavMesh.AllAreas))
                    agent.Warp(snapped.position);
            }

            var desiredSlot = NpcSchedule.ResolveSlot(definition.schedule, hour);
            if (desiredSlot != null && desiredSlot != activeSlot)
            {
                activeSlot = desiredSlot;
                MoveTo(activeSlot.position);
            }

            if (Behavior == NpcBehaviorState.Walking)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    repathTimer -= dt;
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f)
                    {
                        agent.isStopped = true;
                        Behavior = NpcSchedule.PickStationaryBehavior(++behaviorCycle);
                        stateTimer = 3.5f + (behaviorCycle % 3) * 1.5f;
                    }
                    else if (repathTimer <= 0f)
                    {
                        repathTimer = 2.5f;
                        if (NavMesh.SamplePosition(currentDestination, out var hit, 5f, NavMesh.AllAreas))
                            agent.SetDestination(hit.position);
                    }
                }
                else
                {
                    // Fallback horizontal arrival check if NavMesh was not yet ready
                    Vector3 flat = currentDestination - transform.position; flat.y = 0f;
                    if (flat.magnitude <= 0.6f)
                    {
                        Behavior = NpcSchedule.PickStationaryBehavior(++behaviorCycle);
                        stateTimer = 3.5f;
                    }
                }
            }
            else
            {
                if (activeSlot != null)
                {
                    float distFromAnchor = Vector3.Distance(
                        new Vector3(transform.position.x, 0f, transform.position.z),
                        new Vector3(activeSlot.position.x, 0f, activeSlot.position.z));
                    if (distFromAnchor > Mathf.Max(1.5f, activeSlot.wanderRadius + 1.2f))
                    {
                        MoveTo(activeSlot.position);
                    }
                    else
                    {
                        FaceRotation(Quaternion.Euler(0f, activeSlot.facingYaw, 0f), dt);
                        stateTimer -= dt;
                        if (Behavior == NpcBehaviorState.LookingAround)
                        {
                            lookPhase += dt * 1.6f;
                            CurrentLookYaw = Mathf.Sin(lookPhase) * 34f;
                        }
                        else CurrentLookYaw = 0f;

                        if (stateTimer <= 0f)
                        {
                            behaviorCycle++;
                            if (activeSlot.wanderRadius >= 1.2f && behaviorCycle % 3 == 0)
                            {
                                float angle = (behaviorCycle * 1.9f + definition.id.GetHashCode() * 0.13f);
                                Vector3 patrolTarget = activeSlot.position + new Vector3(
                                    Mathf.Cos(angle) * activeSlot.wanderRadius,
                                    0f,
                                    Mathf.Sin(angle) * activeSlot.wanderRadius);
                                MoveTo(patrolTarget);
                            }
                            else
                            {
                                Behavior = NpcSchedule.PickStationaryBehavior(behaviorCycle);
                                stateTimer = 3.5f + (behaviorCycle % 3) * 1.5f;
                            }
                        }
                    }
                }
            }

            if (animateVisual)
            {
                float moveSpeed = agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
                visual?.Animate(Behavior, moveSpeed, CurrentLookYaw, dt);
            }
        }

        public bool MoveTo(Vector3 target)
        {
            currentDestination = target;
            Behavior = NpcBehaviorState.Walking;
            repathTimer = 2.5f;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                if (NavMesh.SamplePosition(target, out var hit, 6f, NavMesh.AllAreas))
                {
                    currentDestination = hit.position;
                    return agent.SetDestination(hit.position);
                }
            }
            return false;
        }

        private void FaceDirection(Vector3 delta, float dt)
        {
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.001f) return;
            FaceRotation(Quaternion.LookRotation(delta.normalized, Vector3.up), dt);
        }

        private void FaceRotation(Quaternion desired, float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 260f * dt);
        }
    }
}
