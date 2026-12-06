using Common;
using Common.Fsm;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Gets the customer off the stool, back onto the NavMesh, and walks it a short distance away from the slot.
    /// Clears the slot on exit so it can take the next customer.
    /// </summary>
    public class CustomerStepAwayFsmAction : FsmAction {
        private readonly Transform agentTransform;
        private readonly NavMeshAgent navAgent;
        private readonly NavMeshMover mover;
        private readonly CustomerAnimation customerAnimation;

        // How far behind the stool (away from the bar) the customer walks to
        private readonly float stepAwayDistance;

        // How far to search for the NavMesh around the stool when getting off it
        private const float GROUND_SAMPLE_RADIUS = 2.0f;

        // Set by Init() before the parent state is entered
        private BarCustomerSlot customerSlot;

        private readonly string finishEvent;

        public CustomerStepAwayFsmAction(FsmState owner, GameObject agentGo, float stepAwayDistance, string finishEvent) : base(owner) {
            this.agentTransform = agentGo.transform;
            this.navAgent = agentGo.GetRequiredComponent<NavMeshAgent>();
            this.mover = agentGo.GetRequiredComponent<NavMeshMover>();
            this.customerAnimation = agentGo.GetRequiredComponent<CustomerAnimation>();

            this.stepAwayDistance = stepAwayDistance;
            this.finishEvent = finishEvent;
            Assertion.IsTrue(this.stepAwayDistance > 0);
        }

        public void Init(BarCustomerSlot customerSlot) {
            Assertion.NotNull(customerSlot);
            this.customerSlot = customerSlot;
        }

        public override void OnEnter() {
            Assertion.NotNull(this.customerSlot); // Init() must be called before entering

            Transform sitPoint = this.customerSlot.SitPoint;
            PutOnGround(sitPoint.position);

            // Behind the stool, opposite the direction the customer faced while sitting
            Vector3 destination = sitPoint.position - sitPoint.forward * this.stepAwayDistance;
            if (!this.mover.MoveTo(destination)) {
                // Nowhere to step to. Go straight back to roaming.
                GetOwner().SendEvent(this.finishEvent);
                return;
            }

            this.customerAnimation.PlayWalk();
        }

        public override void OnUpdate() {
            this.mover.FaceMovementDirection();
            this.customerAnimation.UpdateWalkSpeed();

            if (this.mover.HasArrived()) {
                GetOwner().SendEvent(this.finishEvent);
            }
        }

        public override void OnExit() {
            this.mover.Stop();
            this.customerAnimation.ResetSpeed();

            this.customerSlot.Clear();
            this.customerSlot = null;
        }

        // Re-enables the agent and places it on the NavMesh point nearest the stool
        private void PutOnGround(Vector3 nearPosition) {
            if (this.navAgent.enabled) {
                return; // Never sat down
            }

            this.navAgent.enabled = true;
            if (NavMesh.SamplePosition(nearPosition, out NavMeshHit hit, GROUND_SAMPLE_RADIUS, this.navAgent.areaMask)) {
                this.mover.Warp(hit.position);
            } else {
                Debug.LogWarning("CustomerStepAwayFsmAction: no NavMesh near the slot's SitPoint.", this.agentTransform);
            }
        }
    }
}
