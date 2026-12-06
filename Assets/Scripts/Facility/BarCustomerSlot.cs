using Common;
using Common.Fsm;
using Common.Fsm.Action;
using UnityEngine;

namespace Game {
    public class BarCustomerSlot : MonoBehaviour {
        [SerializeField]
        private Facility facility;
        
        [SerializeField]
        private CustomersHandler customersHandler;

        [SerializeField]
        private Canvas worldUiRoot;

        [SerializeField]
        private RadialProgressBar drinkProgress;

        // Where the customer sits, facing its forward (towards the bar)
        [SerializeField]
        private Transform sitPoint;

        // The next customer that would occupy the slot.
        private Option<GameObject> reservee;
        
        // This is set when the customer is really on the bar slot sitting
        private Option<GameObject> occupant;

        private readonly Fsm fsm = new(nameof(BarCustomerSlot));

        private static readonly AvailableForDrinkCondition AVAILABLE_FOR_DRINK = new();

        private SortedCustomersHandler sortedCustomersHandler;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.customersHandler);
            Assertion.NotNull(this.worldUiRoot);
            Assertion.NotNull(this.drinkProgress);
            Assertion.NotNull(this.sitPoint);

            this.sortedCustomersHandler = 
                new SortedCustomersHandler(this.transform, this.customersHandler.CustomerTransforms);

            PrepareFsm();
        }

        public Transform SitPoint => this.sitPoint;

        // How long a drink takes at the facility's current level
        public float DrinkDuration => this.facility.Data.timeGrowth.ValueAt(this.facility.TimeLevel);

        // Funds earned per finished drink at the facility's current level
        private int DrinkProfit => Mathf.FloorToInt(this.facility.Data.profitGrowth.ValueAt(this.facility.ProfitLevel));
        
        // Events
        private const string RESERVEE_RESOLVED = "ReserveeResolved";
        private const string OCCUPIED = "Occupied";
        private const string FINISHED = "Finished";
        private const string CLEARED = "Cleared";

        // Initial state
        private const string CHECK_RESERVEE = "CheckReservee";

        private void PrepareFsm() {
            // States
            FsmState checkReservee = this.fsm.AddState(CHECK_RESERVEE);
            FsmState waitToBeOccupied = this.fsm.AddState("WaitToBeOccupied");
            FsmState waitDrinkFinished = this.fsm.AddState("WaitDrinkFinished");
            FsmState waitCleared = this.fsm.AddState("WaitCleared");

            // Actions
            // CheckReservee
            {
                // Tried on enter and retried every update until a customer is found. Customers spawn in
                // CustomersHandler.Start(), which can run after this slot is enabled.
                FsmDelegateAction.FsmActionRoutine tryResolve = delegate(FsmState owner) {
                    GameObject customer = this.sortedCustomersHandler.ResolveNearest(AVAILABLE_FOR_DRINK);
                    if (!customer) {
                        return;
                    }

                    this.reservee = Option<GameObject>.AsOption(customer);
                    owner.SendEvent(RESERVEE_RESOLVED);

                    // Inform the customer that it has now a drink slot. Done after the transition so an
                    // immediate Occupy() reaches WaitToBeOccupied.
                    CustomerBehaviour behaviour = customer.GetRequiredComponent<CustomerBehaviour>();
                    behaviour.SetDrinkSlot(this.gameObject);
                };

                checkReservee.AddAction(new FsmDelegateAction(checkReservee, tryResolve, tryResolve));
            }

            // WaitToBeOccupied
            // No actions. Occupy() sends OCCUPIED when the reservee sits down.

            // WaitDrinkFinished
            {
                TimedWaitAction wait = new(waitDrinkFinished, string.Empty, FINISHED);

                // Show the progress and set the wait duration for the facility's current level
                waitDrinkFinished.AddAction(new FsmDelegateAction(waitDrinkFinished, delegate {
                    this.worldUiRoot.gameObject.SetActive(true);
                    this.drinkProgress.SetProgress(0);

                    float duration = this.DrinkDuration;
                    wait.Init(duration);
                }, null, delegate {
                    // This is on exit
                    this.drinkProgress.SetProgress(1);
                    this.worldUiRoot.gameObject.SetActive(false);
                    
                    // Mark the customer as HasDrank, so it will not be resolved again
                    Assertion.IsTrue(this.occupant.IsSome);
                    CustomerBehaviour behaviour = this.occupant.ValueOrError().GetRequiredComponent<CustomerBehaviour>();
                    behaviour.MarkHasDrank();

                    // Earn the drink's profit and show it over the slot
                    int profit = this.DrinkProfit;
                    GameSignals.ADD_FUNDS.Dispatch(profit);
                    GameSignals.SHOW_GAINED_FUNDS.Dispatch(new ShowGainedFunds(this.worldUiRoot.transform, profit));
                }));

                waitDrinkFinished.AddAction(wait);

                // Updates the progress from the elapsed ratio of the wait
                waitDrinkFinished.AddAction(new FsmDelegateAction(waitDrinkFinished, null, delegate {
                    this.drinkProgress.SetProgress(wait.GetRatio());
                }));
            }

            // WaitCleared
            // Tells the customer to step away. It calls Clear() when done, which sends CLEARED. Done on enter
            // rather than on WaitDrinkFinished's exit so an immediate Clear() arrives while in this state.
            waitCleared.AddAction(new FsmDelegateAction(waitCleared, delegate {
                Assertion.IsTrue(this.occupant.IsSome);
                CustomerBehaviour behaviour = this.occupant.ValueOrError().GetRequiredComponent<CustomerBehaviour>();
                behaviour.MarkDrinkFinished();
            }));

            // Transitions
            checkReservee.AddTransition(RESERVEE_RESOLVED, waitToBeOccupied);

            waitToBeOccupied.AddTransition(OCCUPIED, waitDrinkFinished);

            waitDrinkFinished.AddTransition(FINISHED, waitCleared);

            waitCleared.AddTransition(CLEARED, checkReservee);
        }

        // Start the FSM on enable
        private void OnEnable() {
            this.fsm.Start(CHECK_RESERVEE);
        }

        private void Update() {
            this.sortedCustomersHandler.Update();
            this.fsm.Update();
        }

        public void Occupy(GameObject customer) {
            Assertion.IsTrue(this.reservee.IsSome && this.reservee.ValueOrError() == customer);
            this.occupant = Option<GameObject>.AsOption(customer);
            
            this.fsm.SendEvent(OCCUPIED);
        }

        public void Clear() {
            this.occupant = Option<GameObject>.NONE;
            this.reservee = Option<GameObject>.NONE;

            this.fsm.SendEvent(CLEARED);
        }
        
        // Only customers that are free (not drunk recently, not booked by another slot) can reserve the slot
        private sealed class AvailableForDrinkCondition : ICondition<GameObject> {
            public bool IsMet(GameObject customer) {
                return customer.TryGetComponent(out CustomerBehaviour behaviour) && behaviour.IsAvailableForDrink;
            }
        }
    }
}