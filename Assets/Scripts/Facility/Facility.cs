using Common;
using UnityEngine;

namespace Game {
    public class Facility : MonoBehaviour {
        [SerializeField]
        private FacilityData data;

        [SerializeField]
        private GameObject[] levelViews;

        private int level;

        private void Awake() {
            Assertion.NotNull(this.data);
            Assertion.IsTrue(this.levelViews.Length > 0);
            
            // Activate the initial level view
            this.levelViews[this.level].SetActive(true);
        }

        // Considered purchased when level is more than zero
        public bool IsPurchased => this.level > 0;

        public int PurchasePrice => this.data.purchasePrice;

        public void LevelUp() {
            this.levelViews[this.level].SetActive(false);
            ++this.level;
            this.levelViews[this.level].SetActive(true);
        }
    }
}