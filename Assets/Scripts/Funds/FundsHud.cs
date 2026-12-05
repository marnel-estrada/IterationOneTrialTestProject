using Common;
using TMPro;
using UnityEngine;

namespace Game {
    public class FundsHud : MonoBehaviour {
        [SerializeField]
        private TMP_Text fundsLabel;

        private void Awake() {
            Assertion.NotNull(this.fundsLabel);
            
            GameSignals.FUNDS_CHANGED.AddListener(OnFundsChanged);
        }

        private void Start() {
            UpdateView();
        }

        private void UpdateView() {
            int funds = GameQueries.GET_FUNDS.Execute();
            this.fundsLabel.text = TextUtils.AsCommaSeparated(funds);
        }

        private void OnFundsChanged(int currentFunds) {
            this.fundsLabel.text = TextUtils.AsCommaSeparated(currentFunds);
        }
    }
}