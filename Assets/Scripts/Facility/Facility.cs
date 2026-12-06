using System;
using Common;
using UnityEngine;

namespace Game {
    public class Facility : MonoBehaviour {
        [SerializeField]
        private FacilityData data;

        [SerializeField]
        private GameObject[] levelViews;

        [SerializeField]
        private GameObject[] staffList;

        [SerializeField]
        private GameObject[] customerSlotObjects;

        // Highest TimeLevel the serve time upgrade can reach
        [SerializeField]
        private int maxTimeLevel = 50;

        // Note that this is the whole level of the facility (changes look)
        private int level;
        private int customerSlotCountLevel;

        private int profitLevel;
        private int timeLevel;

        private void Awake() {
            Assertion.NotNull(this.data);
            Assertion.IsTrue(this.levelViews.Length > 0);
            Assertion.IsTrue(this.data.upgradesPerLook > 0);
            Assertion.IsTrue(this.maxTimeLevel > 0);

            // Activate the initial level view
            this.levelViews[this.level].SetActive(true);
        }

        // Considered purchased when level is more than zero
        public bool IsPurchased => this.level > 0;

        public int PurchasePrice => this.data.purchasePrice;

        public FacilityData Data => this.data;

        public int Level => this.level;

        public int ProfitLevel => this.profitLevel;

        public int TimeLevel => this.timeLevel;

        // Floored once here so the panel, the indicator and the purchase always agree
        public int ProfitUpgradePrice => Mathf.FloorToInt(this.data.costGrowth.ValueAt(this.profitLevel));

        public int TimeUpgradePrice => Mathf.FloorToInt(this.data.costGrowth.ValueAt(this.timeLevel));

        public int CustomerSlotCountLevel => this.customerSlotCountLevel;

        public int MaxCustomerSlots => this.customerSlotObjects.Length;

        public bool IsMaxCustomerSlots => this.customerSlotCountLevel >= this.customerSlotObjects.Length;

        public int CustomerSlotUpgradePrice => Mathf.FloorToInt(this.data.slotCostGrowth.ValueAt(this.customerSlotCountLevel));

        public bool CanAffordAnyUpgrade => this.IsPurchased
            && (GameQueries.CAN_AFFORD.Execute(this.ProfitUpgradePrice)
                || (!this.IsMaxTimeLevel && GameQueries.CAN_AFFORD.Execute(this.TimeUpgradePrice))
                || (!this.IsMaxCustomerSlots && GameQueries.CAN_AFFORD.Execute(this.CustomerSlotUpgradePrice)));

        // Profit, time and seat upgrades bought after purchase. Purchase sets all three levels to 1, so it doesn't count.
        public int UpgradeCount => this.IsPurchased
            ? (this.profitLevel - 1) + (this.timeLevel - 1) + (this.customerSlotCountLevel - 1)
            : 0;

        public bool IsMaxLook => this.level >= this.levelViews.Length - 1;

        public void LevelUp() {
            Assertion.IsTrue(!this.IsMaxLook); // No view past the last one
            this.levelViews[this.level].SetActive(false);
            ++this.level;
            this.levelViews[this.level].SetActive(true);

            // Covers both the first purchase and later look changes
            GameSignals.FACILITY_LOOK_CHANGED.Dispatch(this);
        }

        public void LevelUpProfit() {
            ++this.profitLevel;
            UpdateLook();
            GameSignals.FACILITY_UPGRADED.Dispatch(this);
        }

        public bool IsMaxTimeLevel => this.timeLevel >= this.maxTimeLevel;

        public void LevelUpTime() {
            Assertion.IsTrue(!this.IsMaxTimeLevel); // Capped at maxTimeLevel
            ++this.timeLevel;
            UpdateLook();
            GameSignals.FACILITY_UPGRADED.Dispatch(this);
        }

        // Moves to the next look every upgradesPerLook upgrades, capped at the last view
        private void UpdateLook() {
            if (!this.IsPurchased) {
                return;
            }

            int targetLevel = Mathf.Min(1 + this.UpgradeCount / this.data.upgradesPerLook, this.levelViews.Length - 1);
            while (this.level < targetLevel) {
                LevelUp();
            }
        }

        public void ActivateStaff(int count) {
            for (int i = 0; i < count; i++) {
                if (i >= this.staffList.Length) {
                    throw new Exception("Not enough staff specified."); // Already pass the specified staff
                }

                GameObject staffGo = this.staffList[i];
                staffGo.SetActive(true);
                
                // Start the behaviour if it exists
                BehaviourComponent behaviour = staffGo.GetComponent<BehaviourComponent>();
                if (behaviour) {
                    behaviour.StartBehaviour();
                }
            }
        }

        // Replaces IncrementSlotCount(). Each level unlocks the next customer slot.
        public void LevelUpCustomerSlots() {
            Assertion.IsTrue(!this.IsMaxCustomerSlots); // No slot object past the last one
            ++this.customerSlotCountLevel;

            for (int i = 0; i < this.customerSlotObjects.Length; i++) {
                this.customerSlotObjects[i].SetActive(i < this.customerSlotCountLevel);
            }

            UpdateLook();
            GameSignals.FACILITY_UPGRADED.Dispatch(this);
        }
    }
}