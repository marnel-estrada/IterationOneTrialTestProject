using Common;
using Common.Signal;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game {
    /// <summary>
    /// Screen space panel for upgrading the bar. Positioned over the bar while open.
    /// Closes when the player taps anywhere in the world other than the bar.
    /// </summary>
    public class BarUpgradePanel : MonoBehaviour {
        // The facility the labels show. Set on purchase; also needed by UpgradeProfit() later.
        [SerializeField]
        private Facility facility;
        
        [SerializeField]
        private TMP_Text currentProfitLabel;
        
        [SerializeField]
        private TMP_Text profitEffectLabel;

        [SerializeField]
        private TMP_Text profitUpgradePriceLabel;

        [SerializeField]
        private Button profitUpgradeButton;
        
        private WorldToRectTransform worldToRect;

        // The object the panel was opened for. Taps on it keep the panel open.
        private Transform target;

        private readonly FormattedText profitEffectText = new("+{0}", 1);
        
        // Cached so adding and removing the listeners doesn't allocate a delegate each time
        private TypedSignal<WorldTapped>.SignalListener onWorldTapped;
        private TypedSignal<Facility>.SignalListener onFacilityPurchased;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.currentProfitLabel);
            Assertion.NotNull(this.profitEffectLabel);
            Assertion.NotNull(this.profitUpgradePriceLabel);
            Assertion.NotNull(this.profitUpgradeButton);

            this.worldToRect = this.GetRequiredComponent<WorldToRectTransform>();

            // Registered for the panel's whole lifetime, not in OnEnable/OnDisable. Closing from inside the
            // listener would otherwise remove it while TypedSignal.Dispatch() is looping over its listeners.
            this.onWorldTapped = OnWorldTapped;
            GameSignals.WORLD_TAPPED.AddListener(this.onWorldTapped);

            this.onFacilityPurchased = OnFacilityPurchased;
            GameSignals.FACILITY_PURCHASED.AddListener(this.onFacilityPurchased);
            
            GameSignals.FUNDS_CHANGED.AddListener(OnFundsChanged);

            // The panel is active in the scene only so Awake() registers the listeners at load.
            // Hidden right away, before the first frame renders.
            Close();
        }

        private void OnDestroy() {
            GameSignals.WORLD_TAPPED.RemoveListener(this.onWorldTapped);
            GameSignals.FACILITY_PURCHASED.RemoveListener(this.onFacilityPurchased);
        }

        public void Open(Transform target) {
            Assertion.NotNull(target);
            this.target = target;

            // Activated first so Awake() has run before worldToRect is used
            this.gameObject.SetActive(true);
            this.worldToRect.SetTarget(target);
        }

        // For the panel's close button
        private void Close() {
            this.gameObject.SetActive(false);
        }

        private void OnWorldTapped(WorldTapped parameter) {
            if (!this.gameObject.activeSelf) {
                return;
            }

            if (parameter.tapped != this.target) {
                Close(); // Tapped outside the bar
            }
        }

        private void OnFacilityPurchased(Facility purchasedFacility) {
            if (this.facility != purchasedFacility) {
                // Not the facility being handled by this handler
                return;
            }

            UpdateView();
        }

        private void UpdateView() {
            int profitLevel = this.facility.ProfitLevel;

            int currentProfit = Mathf.FloorToInt(this.facility.Data.profitGrowth.ValueAt(profitLevel));
            this.currentProfitLabel.text = TextUtils.AsCommaSeparated(currentProfit);
            
            int profitDifference = this.facility.Data.profitGrowth.NextLevelFloorDifference(profitLevel);
            this.profitEffectText.SetParameter(0, TextUtils.AsCommaSeparated(profitDifference));
            
            this.profitEffectLabel.text = this.profitEffectText.ToString();

            int profitPrice = Mathf.FloorToInt(this.facility.Data.costGrowth.ValueAt(profitLevel));
            this.profitUpgradePriceLabel.text = TextUtils.AsCommaSeparated(profitPrice);

            UpdateButtons();
        }

        private void UpdateButtons() {
            int profitPrice = Mathf.FloorToInt(this.facility.Data.costGrowth.ValueAt(this.facility.ProfitLevel));
            this.profitUpgradeButton.interactable = GameQueries.CAN_AFFORD.Execute(profitPrice);
        }

        private void OnFundsChanged(int currentFunds) {
            UpdateButtons();
        }

        // Used as UI handler
        public void UpgradeProfit() {
            int profitPrice = Mathf.FloorToInt(this.facility.Data.costGrowth.ValueAt(this.facility.ProfitLevel));
            if (!GameQueries.CAN_AFFORD.Execute(profitPrice)) {
                return; // Can't afford
            }
            
            GameSignals.SPEND_FUNDS.Dispatch(profitPrice);
            
            this.facility.LevelUpProfit();
            UpdateView();
        }
    }
}
