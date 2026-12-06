using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Roams the agent on the NavMesh: idles for a random duration, then walks to a random nearby point.
    /// </summary>
    public class CustomerRoamFsmAction : FsmAction {
        private readonly Transform agentTransform;
        private readonly NavMeshAgent navAgent;
        private readonly NavMeshMover mover;
        private readonly CustomerAnimation customerAnimation;

        private readonly float idleDurationMin;
        private readonly float idleDurationMax;
        private readonly float roamRadius;

        private readonly Fsm fsm = new(nameof(CustomerRoamFsmAction));

        // Random picks to try per Move before giving up and idling again
        private const int MAX_DESTINATION_ATTEMPTS = 8;

        // How far a random point may be snapped to reach the NavMesh. Kept small so points
        // don't snap onto unrelated, disconnected areas.
        private const float DESTINATION_SAMPLE_RADIUS = 2.0f;

        // Reused for reachability checks so no garbage is produced
        private readonly NavMeshPath path = new();

        // Events
        private const string FINISHED = "Finished";

        // Initial state
        private const string IDLE = "Idle";

        public CustomerRoamFsmAction(FsmState owner, GameObject agentGo, float idleDurationMin,
            float idleDurationMax, float roamRadius, float maxSpeed) : base(owner) {
            this.agentTransform = agentGo.transform;
            this.navAgent = agentGo.GetRequiredComponent<NavMeshAgent>();
            this.mover = agentGo.GetRequiredComponent<NavMeshMover>();
            this.customerAnimation = agentGo.GetRequiredComponent<CustomerAnimation>();

            this.idleDurationMin = idleDurationMin;
            this.idleDurationMax = idleDurationMax;
            this.roamRadius = roamRadius;

            Assertion.IsTrue(this.idleDurationMin <= this.idleDurationMax);
            Assertion.IsTrue(this.roamRadius > 0);
            Assertion.IsTrue(maxSpeed > 0);

            // Rotation is driven manually so it always matches the movement direction
            this.navAgent.updateRotation = false;
            this.navAgent.speed = maxSpeed;

            PrepareFsm();
        }

        private void PrepareFsm() {
            // States
            FsmState idle = this.fsm.AddState(IDLE);
            FsmState move = this.fsm.AddState("Move");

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
                }));

                idle.AddAction(wait);
            }

            // Move
            move.AddAction(new FsmDelegateAction(move, delegate(FsmState owner) {
                // On enter
                if (!TryGetRandomDestination(out Vector3 destination) || !this.mover.MoveTo(destination)) {
                    // No reachable point found. Go back to idle and try again after the pause.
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

        // Picks a random point within roamRadius that the agent can fully reach
        private bool TryGetRandomDestination(out Vector3 destination) {
            int areaMask = this.navAgent.areaMask;

            for (int i = 0; i < MAX_DESTINATION_ATTEMPTS; ++i) {
                Vector2 offset = Random.insideUnitCircle * this.roamRadius;
                Vector3 candidate = this.agentTransform.position + new Vector3(offset.x, 0, offset.y);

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
            this.fsm.Start(IDLE);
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
