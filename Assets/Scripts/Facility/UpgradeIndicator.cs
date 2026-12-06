using Common;
using Common.Signal;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Shows a bobbing arrow over a facility while any of its upgrades is affordable.
    /// </summary>
    public class UpgradeIndicator : MonoBehaviour {
        [SerializeField]
        private Facility facility;

        // The arrow object. Turned on and off; bobbed while shown.
        [SerializeField]
        private Transform indicatorRoot;

        // Arrow position relative to indicatorRoot's parent (the facility). The bob is added on top.
        [SerializeField]
        private Vector3 offset = new(0, 4.5f, 0);

        [SerializeField]
        private float bobHeight = 0.15f;

        [SerializeField]
        private float bobSpeed = 4.0f;

        // Cached so adding and removing the listeners doesn't allocate a delegate each time
        private TypedSignal<int>.SignalListener onFundsChanged;
        private TypedSignal<Facility>.SignalListener onFacilityChanged;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.indicatorRoot);

            this.onFundsChanged = OnFundsChanged;
            this.onFacilityChanged = OnFacilityChanged;
            GameSignals.FUNDS_CHANGED.AddListener(this.onFundsChanged);
            GameSignals.FACILITY_PURCHASED.AddListener(this.onFacilityChanged);
            GameSignals.FACILITY_UPGRADED.AddListener(this.onFacilityChanged);

            Refresh();
        }

        private void OnDestroy() {
            GameSignals.FUNDS_CHANGED.RemoveListener(this.onFundsChanged);
            GameSignals.FACILITY_PURCHASED.RemoveListener(this.onFacilityChanged);
            GameSignals.FACILITY_UPGRADED.RemoveListener(this.onFacilityChanged);
        }

        private void OnFundsChanged(int currentFunds) {
            Refresh();
        }

        private void OnFacilityChanged(Facility changedFacility) {
            if (changedFacility == this.facility) {
                Refresh();
            }
        }

        private void Refresh() {
            bool show = this.facility.CanAffordAnyUpgrade;
            this.indicatorRoot.gameObject.SetActive(show);

            // Only ticks while the arrow is shown
            this.enabled = show;
            if (!show) {
                this.indicatorRoot.localPosition = this.offset;
            }
        }

        private void Update() {
            // Offset read every frame, so tweaking it in the Inspector during Play Mode shows right away
            float bob = Mathf.Sin(Time.time * this.bobSpeed) * this.bobHeight;
            this.indicatorRoot.localPosition = this.offset + new Vector3(0, bob, 0);
        }
    }
}
