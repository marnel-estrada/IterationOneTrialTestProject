using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Opens the bar's upgrade panel when the bar is tapped, once it's purchased.
    /// </summary>
    public class BarTapTarget : MonoBehaviour, ITappable {
        [SerializeField]
        private Facility facility;

        [SerializeField]
        private BarUpgradePanel panel;

        [SerializeField]
        private TapHighlight highlight;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.panel);
            Assertion.NotNull(this.highlight);
        }

        public void Tap() {
            // Tap feedback, even before purchase
            this.highlight.Highlight();

            if (!this.facility.IsPurchased) {
                // PurchaseFacilityHandler's buy UI handles the bar until then
                return;
            }

            this.panel.Open(this.transform);
        }
    }
}
