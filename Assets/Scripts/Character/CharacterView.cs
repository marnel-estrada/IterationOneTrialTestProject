using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// On Awake, turns on one randomly chosen character variant and turns off the rest.
    /// </summary>
    public class CharacterView : MonoBehaviour {
        [SerializeField]
        private GameObject[] variants;

        private void Awake() {
            Assertion.IsTrue(this.variants != null && this.variants.Length > 0);

            // Max is exclusive for the int overload
            int selectedIndex = Random.Range(0, this.variants.Length);

            for (int i = 0; i < this.variants.Length; ++i) {
                GameObject variant = this.variants[i];
                if (variant) {
                    variant.SetActive(i == selectedIndex);
                }
            }
        }
    }
}
