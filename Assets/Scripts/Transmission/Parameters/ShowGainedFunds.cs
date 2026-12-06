using UnityEngine;

namespace Game {
    public readonly struct ShowGainedFunds {
        public readonly Transform target;
        public readonly int amount;

        public ShowGainedFunds(Transform target, int amount) {
            this.target = target;
            this.amount = amount;
        }
    }
}
