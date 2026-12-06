using Common;
using UnityEngine;

namespace Game {
    public class FundsHandler : MonoBehaviour {
        [SerializeField]
        private int initialFunds = 5000;

        private int currentFunds;

        private void Awake() {
            this.currentFunds = this.initialFunds;
            
            // Signal listeners
            GameSignals.SPEND_FUNDS.AddListener(SpendFunds);
            GameSignals.ADD_FUNDS.AddListener(AddFunds);
            
            // Query providers
            GameQueries.GET_FUNDS.RegisterProvider(_ => this.currentFunds);
            GameQueries.CAN_AFFORD.RegisterProvider((int amount) => this.currentFunds >= amount);
        }

        private void SpendFunds(int amount) {
            if (!CanAfford(amount)) {
                return; // Can't afford
            }

            this.currentFunds -= amount;
            Assertion.IsTrue(this.currentFunds >= 0);
            
            GameSignals.FUNDS_CHANGED.Dispatch(this.currentFunds);
        }

        private void AddFunds(int amount) {
            this.currentFunds += amount;
            GameSignals.FUNDS_CHANGED.Dispatch(this.currentFunds);
        }

        private bool CanAfford(int amount) {
            return this.currentFunds >= amount;
        }
    }
}