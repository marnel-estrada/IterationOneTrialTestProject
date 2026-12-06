using Common;
using Common.Signal;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Screen space panel for upgrading the bar. Positioned over the bar while open.
    /// Closes when the player taps anywhere in the world other than the bar.
    /// </summary>
    public class BarUpgradePanel : MonoBehaviour {
        private WorldToRectTransform worldToRect;

        // The object the panel was opened for. Taps on it keep the panel open.
        private Transform target;

        // Cached so adding and removing the listener doesn't allocate a delegate each time
        private TypedSignal<WorldTapped>.SignalListener onWorldTapped;

        private void Awake() {
            this.worldToRect = this.GetRequiredComponent<WorldToRectTransform>();

            // Registered for the panel's whole lifetime, not in OnEnable/OnDisable. Closing from inside the
            // listener would otherwise remove it while TypedSignal.Dispatch() is looping over its listeners.
            this.onWorldTapped = OnWorldTapped;
            GameSignals.WORLD_TAPPED.AddListener(this.onWorldTapped);
        }

        private void OnDestroy() {
            GameSignals.WORLD_TAPPED.RemoveListener(this.onWorldTapped);
        }

        public void Open(Transform target) {
            Assertion.NotNull(target);
            this.target = target;

            // Activated first so Awake() has run before worldToRect is used
            this.gameObject.SetActive(true);
            this.worldToRect.SetTarget(target);
        }

        // For the panel's close button
        public void Close() {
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
    }
}
