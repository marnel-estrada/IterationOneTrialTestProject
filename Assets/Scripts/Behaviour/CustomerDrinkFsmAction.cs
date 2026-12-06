using Common;
using Common.Fsm;
using UnityEngine;
using UnityEngine.AI;

namespace Game {
    /// <summary>
    /// Walks the customer to its assigned bar slot, sits on the stool and drinks until
    /// CustomerBehaviour.MarkDrinkFinished() moves the parent FSM out of this state.
    /// </summary>
    public class CustomerDrinkFsmAction : FsmAction {
        private readonly GameObject agentGo;
        private readonly Transform agentTransform;
        private readonly NavMeshAgent navAgent;
        private readonly NavMeshMover mover;
        private readonly CustomerAnimation customerAnimation;
        private readonly ThoughtBubble thoughtBubble;

        private readonly Fsm fsm = new(nameof(CustomerDrinkFsmAction));

        // Set by Init() before the parent state is entered
        private BarCustomerSlot customerSlot;

        // Events
        private const string ARRIVED = "Arrived";
        private const string SAT = "Sat";

        // Initial state
        private const string MOVE_TO_SLOT = "MoveToSlot";

        public CustomerDrinkFsmAction(FsmState owner, GameObject agentGo) : base(owner) {
            this.agentGo = agentGo;
            this.agentTransform = agentGo.transform;
            this.navAgent = agentGo.GetRequiredComponent<NavMeshAgent>();
            this.mover = agentGo.GetRequiredComponent<NavMeshMover>();
            this.customerAnimation = agentGo.GetRequiredComponent<CustomerAnimation>();
            this.thoughtBubble = agentGo.GetRequiredComponent<ThoughtBubble>();

            PrepareFsm();
        }

        public void Init(BarCustomerSlot customerSlot) {
            Assertion.NotNull(customerSlot);
            this.customerSlot = customerSlot;
        }

        private void PrepareFsm() {
            // States
            FsmState moveToSlot = this.fsm.AddState(MOVE_TO_SLOT);
            FsmState sit = this.fsm.AddState("Sit");
            FsmState waitDrinkFinished = this.fsm.AddState("WaitDrinkFinished");

            // Actions
            // MoveToSlot
            moveToSlot.AddAction(new FsmDelegateAction(moveToSlot, delegate(FsmState owner) {
                // On enter
                if (!this.mover.MoveTo(this.customerSlot.SitPoint.position)) {
                    // No NavMesh near the stool. Sit right away so the slot doesn't wait forever.
                    Debug.LogWarning("CustomerDrinkFsmAction: no NavMesh point near the slot's SitPoint.", this.agentGo);
                    owner.SendEvent(ARRIVED);
                    return;
                }

                this.customerAnimation.PlayWalk();
            }, delegate(FsmState owner) {
                // On update
                this.mover.FaceMovementDirection();
                this.customerAnimation.UpdateWalkSpeed();

                if (this.mover.HasArrived()) {
                    owner.SendEvent(ARRIVED);
                }
            }));

            // Sit
            sit.AddAction(new FsmDelegateAction(sit, delegate(FsmState owner) {
                this.mover.Stop();

                // The agent is disabled so it doesn't pull the customer back onto the NavMesh
                this.navAgent.enabled = false;

                Transform sitPoint = this.customerSlot.SitPoint;
                this.agentTransform.SetPositionAndRotation(sitPoint.position, sitPoint.rotation);
                this.customerAnimation.PlaySitDrink(this.customerSlot.DrinkDuration);

                // Lets the slot start its drink timer
                this.customerSlot.Occupy(this.agentGo);

                this.thoughtBubble.Hide(); // The wish is fulfilled once seated

                owner.SendEvent(SAT);
            }));

            // WaitDrinkFinished
            // No actions. CustomerBehaviour.MarkDrinkFinished() moves the parent FSM out of the Drink state.

            // Transitions
            moveToSlot.AddTransition(ARRIVED, sit);

            sit.AddTransition(SAT, waitDrinkFinished);
        }

        public override void OnEnter() {
            Assertion.NotNull(this.customerSlot); // Init() must be called before entering
            this.fsm.Start(MOVE_TO_SLOT);
        }

        public override void OnUpdate() {
            this.fsm.Update();
        }

        public override void OnExit() {
            this.fsm.Stop();
            this.customerAnimation.ResetSpeed();

            // Covers leaving before sitting, so the bubble never stays visible
            this.thoughtBubble.Hide();

            if (this.navAgent.enabled) {
                // Left before sitting
                this.mover.Stop();
            }

            // When seated, the agent stays disabled. StepAwayFromSlot puts the customer back on the ground.
            this.customerSlot = null;
        }
    }
}
