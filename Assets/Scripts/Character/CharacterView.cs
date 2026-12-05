using Common;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game {
    /// <summary>
    /// On Awake, picks a random gender, then turns on one random variant of that gender and turns off the rest.
    /// </summary>
    public class CharacterView : MonoBehaviour {
        [FormerlySerializedAs("variants")]
        [SerializeField]
        private GameObject[] maleVariants;
        
        [SerializeField]
        private GameObject[] femaleVariants;

        public Gender gender;

        private void Awake() {
            Assertion.IsTrue(this.maleVariants != null && this.maleVariants.Length > 0);
            Assertion.IsTrue(this.femaleVariants != null && this.femaleVariants.Length > 0);

            // Max is exclusive for the int overload
            this.gender = Random.Range(0, 2) == 0 ? Gender.Male : Gender.Female;

            if (this.gender == Gender.Male) {
                ActivateRandom(this.maleVariants);
                DeactivateAll(this.femaleVariants);
            } else {
                ActivateRandom(this.femaleVariants);
                DeactivateAll(this.maleVariants);
            }
        }

        // Activates one random entry and deactivates the rest
        private static void ActivateRandom(GameObject[] variants) {
            int selectedIndex = Random.Range(0, variants.Length);

            for (int i = 0; i < variants.Length; ++i) {
                GameObject variant = variants[i];
                if (variant) {
                    variant.SetActive(i == selectedIndex);
                }
            }
        }

        private static void DeactivateAll(GameObject[] variants) {
            for (int i = 0; i < variants.Length; ++i) {
                GameObject variant = variants[i];
                if (variant) {
                    variant.SetActive(false);
                }
            }
        }
    }

    public enum Gender {
        Male, Female
    }
}
