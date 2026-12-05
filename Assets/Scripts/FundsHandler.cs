using UnityEngine;

namespace Game {
    public class FundsHandler : MonoBehaviour {
        [SerializeField]
        private int initialFunds = 5000;

        private int currentFunds;

        private void Awake() {
            this.currentFunds = this.initialFunds;
            
            // Query providers
            GameQueries.GET_FUNDS.RegisterProvider(_ => this.currentFunds);
            GameQueries.CAN_AFFORD.RegisterProvider((int amount) => this.currentFunds >= amount);
        }
    }
}