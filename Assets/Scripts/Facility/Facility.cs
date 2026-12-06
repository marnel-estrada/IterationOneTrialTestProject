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

        // Note that this is the whole level of the facility (changes look)
        private int level;
        private int customerSlotCount;

        private int profitLevel;
        private int timeLevel;

        private void Awake() {
            Assertion.NotNull(this.data);
            Assertion.IsTrue(this.levelViews.Length > 0);
            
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

        public void LevelUp() {
            this.levelViews[this.level].SetActive(false);
            ++this.level;
            this.levelViews[this.level].SetActive(true);
        }

        public void LevelUpProfit() {
            ++this.profitLevel;
        }

        public void LevelUpTime() {
            ++this.timeLevel;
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

        public void IncrementSlotCount() {
            ++this.customerSlotCount;

            for (int i = 0; i < this.customerSlotObjects.Length; i++) {
                this.customerSlotObjects[i].SetActive(i < this.customerSlotCount);
            }
        }
    }
}