using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Roams the agent on the NavMesh: idles for a random duration, then walks to a random nearby point.
    /// Sometimes walks up to a serving counter instead and faces it while idling.
    /// </summary>
    public class CustomerRoamFsmAction : FsmAction {
        private readonly Transform agentTransform;
        private readonly NavMeshAgent navAgent;
        private readonly NavMeshMover mover;
        private readonly CustomerAnimation customerAnimation;

        private readonly float idleDurationMin;
        private readonly float idleDurationMax;
        private readonly float roamRadius;
        private readonly float servingVisitChance;

        // Set after spawn. Empty means plain random roaming.
        private Transform[] servingPoints = System.Array.Empty<Transform>();

        // The serving point the current move is heading to. Null for a random move.
        private Transform visitedServingPoint;

        // Rotation the agent turns to while idling at a serving counter
        private Quaternion facingTarget;
        private bool hasFacingTarget;

        private readonly Fsm fsm = new(nameof(CustomerRoamFsmAction));

        // Random picks to try per Move before giving up and idling again
        private const int MAX_DESTINATION_ATTEMPTS = 8;

        // How far a random point may be snapped to reach the NavMesh. Kept small so points
        // don't snap onto unrelated, disconnected areas.
        private const float DESTINATION_SAMPLE_RADIUS = 2.0f;

        // Radius around a serving point to pick a destination in. Generators are about 11 units wide,
        // so this covers their whole front. Points on the counter snap to its nearest walkable edge.
        private const float SERVING_VISIT_RADIUS = 6.0f;

        // Half the length of a serving counter along its local X. Used to face the nearest part of it.
        private const float SERVING_COUNTER_HALF_LENGTH = 5.5f;

        // Degrees per second when turning to face a counter
        private const float FACE_COUNTER_TURN_SPEED = 360.0f;

        // Reused for reachability checks so no garbage is produced
        private readonly NavMeshPath path = new();

        // Events
        private const string FINISHED = "Finished";

        // Initial state
        private const string IDLE = "Idle";
        private const string MOVE = "Move";

        public CustomerRoamFsmAction(FsmState owner, GameObject agentGo, float idleDurationMin,
            float idleDurationMax, float roamRadius, float maxSpeed, float servingVisitChance) : base(owner) {
            this.agentTransform = agentGo.transform;
            this.navAgent = agentGo.GetRequiredComponent<NavMeshAgent>();
            this.mover = agentGo.GetRequiredComponent<NavMeshMover>();
            this.customerAnimation = agentGo.GetRequiredComponent<CustomerAnimation>();

            this.idleDurationMin = idleDurationMin;
            this.idleDurationMax = idleDurationMax;
            this.roamRadius = roamRadius;
            this.servingVisitChance = servingVisitChance;

            Assertion.IsTrue(this.idleDurationMin <= this.idleDurationMax);
            Assertion.IsTrue(this.roamRadius > 0);
            Assertion.IsTrue(maxSpeed > 0);
            Assertion.IsTrue(servingVisitChance >= 0 && servingVisitChance <= 1);

            // Rotation is driven manually so it always matches the movement direction
            this.navAgent.updateRotation = false;
            this.navAgent.speed = maxSpeed;

            PrepareFsm();
        }

        public void SetServingPoints(Transform[] servingPoints) {
            Assertion.NotNull(servingPoints);
            this.servingPoints = servingPoints;
        }

        private void PrepareFsm() {
            // States
            FsmState idle = this.fsm.AddState(IDLE);
            FsmState move = this.fsm.AddState(MOVE);

            // Actions
            // Idle
            {
                TimedWaitAction wait = new(idle, string.Empty, FINISHED);

                // Action that stops the agent and sets a random duration
                idle.AddAction(new FsmDelegateAction(idle, delegate {
                    this.mover.Stop();
                    this.customerAnimation.PlayIdle();

                    float waitDuration = Random.Range(this.idleDurationMin, this.idleDurationMax);
                    wait.Init(waitDuration);

                    // Face the counter if this idle follows a visit to one
                    this.hasFacingTarget = this.visitedServingPoint
                        && TryGetCounterFacing(this.visitedServingPoint, out this.facingTarget);
                    this.visitedServingPoint = null;
                }, delegate {
                    // On update. Turns towards the counter over a few frames instead of snapping.
                    if (this.hasFacingTarget) {
                        this.agentTransform.rotation = Quaternion.RotateTowards(this.agentTransform.rotation,
                            this.facingTarget, FACE_COUNTER_TURN_SPEED * Time.deltaTime);
                    }
                }));

                idle.AddAction(wait);
            }

            // Move
            move.AddAction(new FsmDelegateAction(move, delegate(FsmState owner) {
                // On enter
                if (!TryGetDestination(out Vector3 destination) || !this.mover.MoveTo(destination)) {
                    // No reachable point found. Go back to idle and try again after the pause.
                    this.visitedServingPoint = null;
                    owner.SendEvent(FINISHED);
                    return;
                }

                this.customerAnimation.PlayWalk();
            }, delegate(FsmState owner) {
                // On update
                this.mover.FaceMovementDirection();
                this.customerAnimation.UpdateWalkSpeed();

                if (this.mover.HasArrived()) {
                    owner.SendEvent(FINISHED);
                }
            }));

            // Transitions
            idle.AddTransition(FINISHED, move);
            move.AddTransition(FINISHED, idle);
        }

        // Sometimes heads to a serving point, otherwise to a random nearby point.
        // Falls back to a random point if the serving point can't be reached.
        private bool TryGetDestination(out Vector3 destination) {
            this.visitedServingPoint = null;

            if (this.servingPoints.Length > 0 && Random.value < this.servingVisitChance
                && TryGetServingDestination(out destination)) {
                return true;
            }

            return TryGetReachablePointAround(this.agentTransform.position, this.roamRadius, out destination);
        }

        private bool TryGetServingDestination(out Vector3 destination) {
            Transform servingPoint = this.servingPoints[Random.Range(0, this.servingPoints.Length)];
            if (!servingPoint) {
                destination = default; // Destroyed
                return false;
            }

            if (!TryGetReachablePointAround(servingPoint.position, SERVING_VISIT_RADIUS, out destination)) {
                return false;
            }

            this.visitedServingPoint = servingPoint;
            return true;
        }

        // Faces the nearest point along the counter's length, so customers near either end still look at it
        private bool TryGetCounterFacing(Transform servingPoint, out Quaternion rotation) {
            Vector3 position = this.agentTransform.position;
            Vector3 axis = servingPoint.right; // Counters run along their local X
            float along = Mathf.Clamp(Vector3.Dot(position - servingPoint.position, axis),
                -SERVING_COUNTER_HALF_LENGTH, SERVING_COUNTER_HALF_LENGTH);

            Vector3 toCounter = servingPoint.position + axis * along - position;
            toCounter.y = 0;
            if (toCounter.sqrMagnitude < 0.0001f) {
                rotation = default; // Standing on the axis itself
                return false;
            }

            rotation = Quaternion.LookRotation(toCounter, Vector3.up);
            return true;
        }

        // Picks a random point within radius of center that the agent can fully reach
        private bool TryGetReachablePointAround(Vector3 center, float radius, out Vector3 destination) {
            int areaMask = this.navAgent.areaMask;

            for (int i = 0; i < MAX_DESTINATION_ATTEMPTS; ++i) {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 candidate = center + new Vector3(offset.x, 0, offset.y);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, DESTINATION_SAMPLE_RADIUS, areaMask)) {
                    continue;
                }

                // Reject points on disconnected areas (outside the walls, the yacht, open sea)
                if (this.navAgent.CalculatePath(hit.position, this.path) && this.path.status == NavMeshPathStatus.PathComplete) {
                    destination = hit.position;
                    return true;
                }
            }

            destination = default;
            return false;
        }

        public override void OnEnter() {
            // A move cut short by a drink must not make the next idle face an old counter
            this.visitedServingPoint = null;
            this.fsm.Start(MOVE);
        }

        public override void OnUpdate() {
            this.fsm.Update();
        }

        public override void OnExit() {
            this.fsm.Stop();
            this.mover.Stop();
            this.customerAnimation.ResetSpeed();
        }
    }
}
