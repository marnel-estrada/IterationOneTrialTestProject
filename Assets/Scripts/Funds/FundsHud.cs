using Common;
using Common.Signal;
using TMPro;
using UnityEngine;

namespace Game {
    public class FundsHud : MonoBehaviour {
        [SerializeField]
        private TMP_Text fundsLabel;

        [SerializeField]
        private float popDuration = 0.5f;

        // Peak extra scale at the start of the pop (0.3 = 130%)
        [SerializeField]
        private float popStrength = 0.3f;

        private RectTransform labelTransform;
        private Vector3 restScale;
        private CountdownTimer popTimer;

        // Last shown amount, so only increases pop
        private int lastFunds;

        // Cached so adding and removing the listener doesn't allocate a delegate each time
        private TypedSignal<int>.SignalListener onFundsChanged;

        private void Awake() {
            Assertion.NotNull(this.fundsLabel);
            Assertion.IsTrue(this.popDuration > 0);

            this.labelTransform = this.fundsLabel.rectTransform;
            this.restScale = this.labelTransform.localScale;
            this.popTimer = new CountdownTimer(this.popDuration);

            this.onFundsChanged = OnFundsChanged;
            GameSignals.FUNDS_CHANGED.AddListener(this.onFundsChanged);
        }

        private void OnDestroy() {
            GameSignals.FUNDS_CHANGED.RemoveListener(this.onFundsChanged);
        }

        private void Start() {
            UpdateView();

            // Disabled here rather than in Awake(), since Start() doesn't run on a disabled component
            this.enabled = false; // Only updates during the pop
        }

        private void UpdateView() {
            this.lastFunds = GameQueries.GET_FUNDS.Execute();
            this.fundsLabel.text = TextUtils.AsCommaSeparated(this.lastFunds);
        }

        private void OnFundsChanged(int currentFunds) {
            this.fundsLabel.text = TextUtils.AsCommaSeparated(currentFunds);

            bool added = currentFunds > this.lastFunds;
            this.lastFunds = currentFunds;
            if (!added) {
                return; // Spending doesn't pop
            }

            // Restarts if funds arrive again mid-pop
            this.popTimer.Reset(this.popDuration);
            this.enabled = true;
        }

        private void Update() {
            this.popTimer.Update();
            if (this.popTimer.HasElapsed()) {
                this.labelTransform.localScale = this.restScale;
                this.enabled = false;
                return;
            }

            // Decaying wobble: grows, dips slightly under rest size, then settles
            float t = this.popTimer.GetRatio();
            float wobble = Mathf.Sin(t * Mathf.PI * 3) * (1 - t) * this.popStrength;
            this.labelTransform.localScale = this.restScale * (1 + wobble);
        }
    }
}
