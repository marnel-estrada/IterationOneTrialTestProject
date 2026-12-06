using Common;
using TMPro;
using UnityEngine;

namespace Game {
    public class PurchaseFacilityHandler : MonoBehaviour {
        [SerializeField]
        private Facility facility;

        [SerializeField]
        private TMP_Text priceLabel;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.priceLabel);

            this.priceLabel.text = TextUtils.AsCommaSeparated(this.facility.PurchasePrice);
            
            // Show only when the facility is not yet purchased
            this.gameObject.SetActive(!this.facility.IsPurchased);
        }

        // Used as UI handler
        public void Buy() {
            if (!GameQueries.CAN_AFFORD.Execute(this.facility.PurchasePrice)) {
                return; // Can't afford
            }
            
            GameSignals.SPEND_FUNDS.Dispatch(this.facility.PurchasePrice);
            this.facility.LevelUp();
            this.facility.ActivateStaff(1); // Activate at least 1 staff

            // While these three set their levels to 1, UpgradeCount is briefly negative. Harmless: the look only
            // moves forward, and integer division keeps the target look at 1.
            this.facility.LevelUpCustomerSlots();
            this.facility.LevelUpProfit();
            this.facility.LevelUpTime();

            // After all level ups so listeners read the purchased state (ProfitLevel is 1 here)
            GameSignals.FACILITY_PURCHASED.Dispatch(this.facility);
            
            // Hide since the facility is already purchased
            this.gameObject.SetActive(false);
        }
    }
}