using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// World space thought bubble that shows an icon of what its owner wants.
    /// </summary>
    public class ThoughtBubble : MonoBehaviour {
        // Root of the bubble. Its object also has FaceCamera so it stays readable.
        [SerializeField]
        private GameObject bubbleRoot;

        [SerializeField]
        private SpriteRenderer iconRenderer;

        private void Awake() {
            Assertion.NotNull(this.bubbleRoot);
            Assertion.NotNull(this.iconRenderer);

            Hide();
        }

        public void Show(Sprite icon) {
            Assertion.NotNull(icon);
            this.iconRenderer.sprite = icon;
            this.bubbleRoot.SetActive(true);
        }

        public void Hide() {
            this.bubbleRoot.SetActive(false);
        }
    }
}
