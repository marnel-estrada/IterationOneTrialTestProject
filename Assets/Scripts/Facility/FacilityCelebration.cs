using Common;
using Common.Signal;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Celebrates a facility's new look or an upgrade: a squash-and-stretch pop, a strong flash and a confetti burst.
    /// </summary>
    public class LookChangeCelebration : MonoBehaviour {
        [SerializeField]
        private Facility facility;

        // Parent of the level views. Scaled for the pop.
        [SerializeField]
        private Transform modelRoot;

        [SerializeField]
        private TapHighlight highlight;

        [SerializeField]
        private ParticleSystem confetti;

        [SerializeField]
        private float popDuration = 0.6f;

        // How far the model stretches up at the start of the pop
        [SerializeField]
        private float popStrength = 0.25f;

        [SerializeField]
        private Color flashColor = new(1, 1, 1, 0.8f);

        private Vector3 restScale;
        private CountdownTimer popTimer;

        // Cached so adding and removing the listeners doesn't allocate a delegate each time
        private TypedSignal<Facility>.SignalListener onCelebrate;

        private void Awake() {
            Assertion.NotNull(this.facility);
            Assertion.NotNull(this.modelRoot);
            Assertion.NotNull(this.highlight);
            Assertion.NotNull(this.confetti);
            Assertion.IsTrue(this.popDuration > 0);

            this.restScale = this.modelRoot.localScale;
            this.popTimer = new CountdownTimer(this.popDuration);

            // Same celebration for a new look (including the first purchase) and for every upgrade
            this.onCelebrate = OnCelebrate;
            GameSignals.FACILITY_LOOK_CHANGED.AddListener(this.onCelebrate);
            GameSignals.FACILITY_UPGRADED.AddListener(this.onCelebrate);

            this.enabled = false; // Only updates during the pop
        }

        private void OnDestroy() {
            GameSignals.FACILITY_LOOK_CHANGED.RemoveListener(this.onCelebrate);
            GameSignals.FACILITY_UPGRADED.RemoveListener(this.onCelebrate);
        }

        private void OnCelebrate(Facility changedFacility) {
            if (changedFacility != this.facility) {
                return;
            }

            this.popTimer.Reset(this.popDuration);
            this.enabled = true;

            this.highlight.Flash(this.flashColor, this.popDuration);

            this.confetti.Clear();
            this.confetti.Play();
        }

        private void Update() {
            this.popTimer.Update();
            if (this.popTimer.HasElapsed()) {
                this.modelRoot.localScale = this.restScale;
                this.enabled = false;
                return;
            }

            // Wobble that decays to rest: stretches up and thins, then squashes, a few times
            float t = this.popTimer.GetRatio();
            float wobble = Mathf.Sin(t * Mathf.PI * 3) * (1 - t) * this.popStrength;
            this.modelRoot.localScale = new Vector3(
                this.restScale.x * (1 - wobble * 0.5f),
                this.restScale.y * (1 + wobble),
                this.restScale.z * (1 - wobble * 0.5f));
        }
    }
}
