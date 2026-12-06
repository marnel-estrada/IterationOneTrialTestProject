using UnityEngine;

namespace Game {
    public readonly struct WorldTapped {
        // Transform of the ITappable that was hit, or null when the tap hit nothing tappable
        public readonly Transform tapped;

        public WorldTapped(Transform tapped) {
            this.tapped = tapped;
        }
    }
}
