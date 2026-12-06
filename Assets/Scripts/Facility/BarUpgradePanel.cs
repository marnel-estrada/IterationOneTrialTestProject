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

        [SerializeField]
        private TMP_Text currentTimeLabel;

        [SerializeField]
        private TMP_Text timeEffectLabel;

        [SerializeField]
        private TMP_Text timeUpgradePriceLabel;

        [SerializeField]
        private Button timeUpgradeButton;

        [SerializeField]
        private TMP_Text currentSlotsLabel;

        [SerializeField]
        private TMP_Text slotEffectLabel;

        [SerializeField]
        private TMP_Text slotUpgradePriceLabel;

        [SerializeField]
        private Button slotUpgradeButton;

        private WorldToRectTransform worldToRect;

        // The object the panel was opened for. Taps on it keep the panel open.
        private Transform target;

        private readonly FormattedText profitEffectText = new("+{0}", 1);

        // No "+": the time difference is negative (faster) and already carries its sign
        private readonly FormattedText currentTimeText = new("{0}s", 1);
        private readonly FormattedText timeEffectText = new("{0}s", 1);

        private readonly FormattedText currentSlotsText = new("{0}/{1}", 2);

        // Cached so adding and removing the listeners doesn't allocate a delegate each time
        private TypedSignal<WorldTapped>.SignalListener onWorldTapped;
        private TypedSignal<Facility>.SignalListener onFacilityPurchased;
        private TypedSignal<int>.SignalListener onFundsChanged;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.currentProfitLabel);
            Assertion.NotNull(this.profitEffectLabel);
            Assertion.NotNull(this.profitUpgradePriceLabel);
            Assertion.NotNull(this.profitUpgradeButton);
            Assertion.NotNull(this.currentTimeLabel);
            Assertion.NotNull(this.timeEffectLabel);
            Assertion.NotNull(this.timeUpgradePriceLabel);
            Assertion.NotNull(this.timeUpgradeButton);
            Assertion.NotNull(this.currentSlotsLabel);
            Assertion.NotNull(this.slotEffectLabel);
            Assertion.NotNull(this.slotUpgradePriceLabel);
            Assertion.NotNull(this.slotUpgradeButton);

            this.worldToRect = this.GetRequiredComponent<WorldToRectTransform>();

            // Registered for the panel's whole lifetime, not in OnEnable/OnDisable. Closing from inside the
            // listener would otherwise remove it while TypedSignal.Dispatch() is looping over its listeners.
            this.onWorldTapped = OnWorldTapped;
            GameSignals.WORLD_TAPPED.AddListener(this.onWorldTapped);

            this.onFacilityPurchased = OnFacilityPurchased;
            GameSignals.FACILITY_PURCHASED.AddListener(this.onFacilityPurchased);
            
            this.onFundsChanged = OnFundsChanged;
            GameSignals.FUNDS_CHANGED.AddListener(this.onFundsChanged);

            // The panel is active in the scene only so Awake() registers the listeners at load.
            // Hidden right away, before the first frame renders.
            Close();
        }

        private void OnDestroy() {
            GameSignals.WORLD_TAPPED.RemoveListener(this.onWorldTapped);
            GameSignals.FACILITY_PURCHASED.RemoveListener(this.onFacilityPurchased);
            GameSignals.FUNDS_CHANGED.RemoveListener(this.onFundsChanged);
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

            this.profitUpgradePriceLabel.text = TextUtils.AsCommaSeparated(this.facility.ProfitUpgradePrice);

            int timeLevel = this.facility.TimeLevel;

            float currentTime = this.facility.Data.timeGrowth.ValueAt(timeLevel);
            this.currentTimeText.SetParameter(0, TextUtils.AsCommaSeparated(currentTime));
            this.currentTimeLabel.text = this.currentTimeText.ToString();

            if (this.facility.IsMaxTimeLevel) {
                this.timeEffectLabel.text = "MAX";
                this.timeUpgradePriceLabel.text = "-";
            } else {
                // Float difference: time steps are fractions of a second
                float timeDifference = this.facility.Data.timeGrowth.NextLevelDifference(timeLevel);
                this.timeEffectText.SetParameter(0, TextUtils.AsCommaSeparated(timeDifference));
                this.timeEffectLabel.text = this.timeEffectText.ToString();

                this.timeUpgradePriceLabel.text = TextUtils.AsCommaSeparated(this.facility.TimeUpgradePrice);
            }

            this.currentSlotsText.SetParameter(0, TextUtils.AsCommaSeparated(this.facility.CustomerSlotCountLevel));
            this.currentSlotsText.SetParameter(1, TextUtils.AsCommaSeparated(this.facility.MaxCustomerSlots));
            this.currentSlotsLabel.text = this.currentSlotsText.ToString();

            if (this.facility.IsMaxCustomerSlots) {
                this.slotEffectLabel.text = "MAX";
                this.slotUpgradePriceLabel.text = "-";
            } else {
                this.slotEffectLabel.text = "+1"; // Each level unlocks one slot
                this.slotUpgradePriceLabel.text = TextUtils.AsCommaSeparated(this.facility.CustomerSlotUpgradePrice);
            }

            UpdateButtons();
        }

        private void UpdateButtons() {
            this.profitUpgradeButton.interactable = GameQueries.CAN_AFFORD.Execute(this.facility.ProfitUpgradePrice);
            this.timeUpgradeButton.interactable = !this.facility.IsMaxTimeLevel
                && GameQueries.CAN_AFFORD.Execute(this.facility.TimeUpgradePrice);
            this.slotUpgradeButton.interactable = !this.facility.IsMaxCustomerSlots
                && GameQueries.CAN_AFFORD.Execute(this.facility.CustomerSlotUpgradePrice);
        }

        private void OnFundsChanged(int currentFunds) {
            UpdateButtons();
        }

        // Used as UI handler
        public void UpgradeProfit() {
            int profitPrice = this.facility.ProfitUpgradePrice;
            if (!GameQueries.CAN_AFFORD.Execute(profitPrice)) {
                return; // Can't afford
            }

            GameSignals.SPEND_FUNDS.Dispatch(profitPrice);

            this.facility.LevelUpProfit();
            UpdateView();
        }

        // Used as UI handler
        public void UpgradeTime() {
            if (this.facility.IsMaxTimeLevel) {
                return; // Serve time fully upgraded
            }

            int timePrice = this.facility.TimeUpgradePrice;
            if (!GameQueries.CAN_AFFORD.Execute(timePrice)) {
                return; // Can't afford
            }

            GameSignals.SPEND_FUNDS.Dispatch(timePrice);

            this.facility.LevelUpTime();
            UpdateView();
        }

        // Used as UI handler
        public void UpgradeCustomerSlots() {
            if (this.facility.IsMaxCustomerSlots) {
                return; // All slots unlocked
            }

            int slotPrice = this.facility.CustomerSlotUpgradePrice;
            if (!GameQueries.CAN_AFFORD.Execute(slotPrice)) {
                return; // Can't afford
            }

            GameSignals.SPEND_FUNDS.Dispatch(slotPrice);

            this.facility.LevelUpCustomerSlots();
            UpdateView();
        }
    }
}
