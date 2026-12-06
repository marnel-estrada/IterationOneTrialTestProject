using Common;
using TMPro;
using UnityEngine;

namespace Game {
    public class FundsGainedView : MonoBehaviour {
        [SerializeField]
        private TMP_Text fundsLabel;

        [SerializeField]
        private float showDuration = 1.5f;

        private SwarmItem swarmItem;
        private CountdownTimer showTimer;

        private void Awake() {
            Assertion.NotNull(this.fundsLabel);

            this.swarmItem = this.GetRequiredComponent<SwarmItem>();
            this.showTimer = new CountdownTimer(this.showDuration);
        }

        private readonly FormattedText fundsText = new("+{0}", 1);

        public void Init(int amount) {
            this.fundsText.SetParameter(0, TextUtils.AsCommaSeparated(amount));
            this.fundsLabel.text = this.fundsText.ToString();

            this.showTimer.Reset(this.showDuration);
            this.gameObject.SetActive(true);
        }

        private void Update() {
            this.showTimer.Update();
            if (this.showTimer.HasElapsed()) {
                this.swarmItem.Recycle();
            }
        }
    }
}