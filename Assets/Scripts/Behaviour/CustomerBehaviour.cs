using Common;
using Common.Fsm;
using UnityEngine;

namespace Game {
    /// <summary>
    /// We are implementing the customer behaviour using hierarchical FSM.
    /// </summary>
    public class CustomerBehaviour : MonoBehaviour {
        [SerializeField]
        private float idleDurationMin = 3.0f;
        
        [SerializeField]
        private float idleDurationMax = 5.0f;

        [SerializeField]
        private float roamRadius = 50;

        // Chance that each roam move heads to a serving generator instead of a random point
        [SerializeField, Range(0, 1)]
        private float servingVisitChance = 0.4f;

        [SerializeField]
        private float minRandomSpeed = 1.0f;
        
        [SerializeField]
        private float maxRandomSpeed = 2.0f;

        // How far behind the stool the customer walks after drinking
        [SerializeField]
        private float stepAwayDistance = 1.5f;

        [SerializeField]
        private bool hasDrank;

        [SerializeField]
        private float resetHasDrankDuration = 120; // Two minutes

        // Shown in the thought bubble while walking to the bar
        [SerializeField]
        private Sprite drinkIcon;
        
        private readonly Fsm fsm = new(nameof(CustomerBehaviour));

        private Option<GameObject> customerSlot;

        private CustomerRoamFsmAction roamAction;

        private CustomerDrinkFsmAction drinkAction;

        private CustomerStepAwayFsmAction stepAwayAction;

        private ThoughtBubble thoughtBubble;

        private readonly CountdownTimer resetHasDrankTimer = new(1); 

        private void Awake() {
            Assertion.NotNull(this.drinkIcon);
            this.thoughtBubble = this.GetRequiredComponent<ThoughtBubble>();

            PrepareFsm();
            
            this.resetHasDrankTimer.Reset(this.resetHasDrankDuration);
        }

        // Events
        private const string MARKED_TO_DRINK = "MarkedToDrink";
        private const string DRINK_FINISHED = "DrinkFinished";
        private const string FINISHED = "Finished";
        
        // Initial state
        private const string ROAM = "Roam";

        private void PrepareFsm() {
            // States
            FsmState roam = this.fsm.AddState(ROAM);
            FsmState drink = this.fsm.AddState("Drink");
            FsmState stepAwayFromSlot = this.fsm.AddState("StepAwayFromSlot");

            // Actions
            float moveSpeed = Random.Range(this.minRandomSpeed, this.maxRandomSpeed);
            this.roamAction = new CustomerRoamFsmAction(roam, this.gameObject, this.idleDurationMin,
                this.idleDurationMax, this.roamRadius, moveSpeed, this.servingVisitChance);
            roam.AddAction(this.roamAction);

            this.drinkAction = new CustomerDrinkFsmAction(drink, this.gameObject);
            drink.AddAction(this.drinkAction);

            this.stepAwayAction = new CustomerStepAwayFsmAction(stepAwayFromSlot, this.gameObject,
                this.stepAwayDistance, FINISHED);
            stepAwayFromSlot.AddAction(this.stepAwayAction);

            // Transitions
            roam.AddTransition(MARKED_TO_DRINK, drink);
            
            drink.AddTransition(DRINK_FINISHED, stepAwayFromSlot);
            
            stepAwayFromSlot.AddTransition(FINISHED, roam);
        }

        private void Start() {
            // Started in Start() instead of Awake() so CharacterView has already picked the gender
            this.fsm.Start(ROAM);
        }

        private void Update() {
            this.fsm.Update();
            
            if (!this.hasDrank) {
                return;
            }

            // Update the timer that resets HasDrank. We did it this way so we don't have to implement an exit
            // behavior.
            this.resetHasDrankTimer.Update();
            if (this.resetHasDrankTimer.HasElapsed()) {
                this.hasDrank = false; // Time to reset
            }
        }
        
        public bool HasDrank => this.hasDrank;

        // Free to be booked by a slot: hasn't drunk recently and isn't already booked or drinking
        public bool IsAvailableForDrink => !this.hasDrank && this.customerSlot.IsNone;

        public void MarkHasDrank() {
            this.hasDrank = true;
            this.resetHasDrankTimer.Reset();

            // Booking ends with the drink. The step-away action keeps its own slot reference.
            this.customerSlot = Option<GameObject>.NONE;
        }

        public void SetDrinkSlot(GameObject customerSlot) {
            Assertion.NotNull(customerSlot);
            Assertion.IsTrue(this.customerSlot.IsNone); // A booked customer must never be booked again
            this.customerSlot = Option<GameObject>.AsOption(customerSlot);
            BarCustomerSlot slot = customerSlot.GetRequiredComponent<BarCustomerSlot>();
            this.drinkAction.Init(slot);
            this.stepAwayAction.Init(slot);

            // Shown before the event so a customer that sits right away (no NavMesh near the slot)
            // still gets hidden by CustomerDrinkFsmAction once seated
            this.thoughtBubble.Show(this.drinkIcon);

            this.fsm.SendEvent(MARKED_TO_DRINK);
        }

        // Called by CustomersHandler right after spawning, before Start() starts the FSM
        public void SetServingPoints(Transform[] servingPoints) {
            this.roamAction.SetServingPoints(servingPoints);
        }

        public void MarkDrinkFinished() {
            this.fsm.SendEvent(DRINK_FINISHED);
        }
    }
}