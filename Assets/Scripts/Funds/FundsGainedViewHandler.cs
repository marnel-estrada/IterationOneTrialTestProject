using Common;
using UnityEngine;

namespace Game {
    public class FundsGainedViewHandler : MonoBehaviour {
        [SerializeField]
        private PrefabManager pool;

        private const string FUNDS_GAINED_PREFAB = "FundsGained";

        private void Awake() {
            Assertion.NotNull(this.pool);

            GameSignals.SHOW_GAINED_FUNDS.AddListener(ShowGainedFunds);
        }

        private void ShowGainedFunds(ShowGainedFunds parameter) {
            GameObject spawned = this.pool.Request(FUNDS_GAINED_PREFAB);

            // Places the item over the target and keeps it there while shown
            WorldToRectTransform worldToRect = spawned.GetRequiredComponent<WorldToRectTransform>();
            worldToRect.SetTarget(parameter.target);

            FundsGainedView view = spawned.GetRequiredComponent<FundsGainedView>();
            view.Init(parameter.amount);
        }
    }
}
