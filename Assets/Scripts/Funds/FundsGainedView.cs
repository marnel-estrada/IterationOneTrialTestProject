using Common;
using TMPro;
using UnityEngine;

namespace Game {
    public class FundsGainedView : MonoBehaviour {
        [SerializeField]
        private TMP_Text fundsLabel;

        [SerializeField]
        private float showDuration = 1.5f;

        // How long the label takes to pop from zero to full size when shown
        [SerializeField]
        private float scaleInDuration = 0.25f;

        private SwarmItem swarmItem;
        private CountdownTimer showTimer;

        private void Awake() {
            Assertion.NotNull(this.fundsLabel);
            Assertion.IsTrue(this.scaleInDuration > 0);

            this.swarmItem = this.GetRequiredComponent<SwarmItem>();
            this.showTimer = new CountdownTimer(this.showDuration);
        }

        private readonly FormattedText fundsText = new("+{0}", 1);

        public void Init(int amount) {
            this.fundsText.SetParameter(0, TextUtils.AsCommaSeparated(amount));
            this.fundsLabel.text = this.fundsText.ToString();

            this.fundsLabel.rectTransform.localScale = Vector3.zero;

            this.showTimer.Reset(this.showDuration);
            this.gameObject.SetActive(true);
        }

        private void Update() {
            this.showTimer.Update();

            // Reuses showTimer's elapsed time instead of keeping a second timer
            float polledTime = this.showTimer.GetPolledTime();
            if (polledTime < this.scaleInDuration) {
                float scale = EaseOutBack(polledTime / this.scaleInDuration);
                this.fundsLabel.rectTransform.localScale = new Vector3(scale, scale, 1);
            } else {
                this.fundsLabel.rectTransform.localScale = Vector3.one;
            }

            if (this.showTimer.HasElapsed()) {
                this.swarmItem.Recycle();
            }
        }

        // Overshoots slightly past 1 then settles, which gives the pop feel
        private static float EaseOutBack(float t) {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1;
            float u = t - 1;
            return 1 + c3 * u * u * u + c1 * u * u;
        }
    }
}