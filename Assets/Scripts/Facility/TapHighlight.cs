using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Briefly flashes a model's renderers when Highlight() is called, fading back to normal.
    /// Needs materials that use the Game/Unlit Texture Highlight shader; others are left as they are.
    /// </summary>
    public class TapHighlight : MonoBehaviour {
        private static readonly int HIGHLIGHT_COLOR = Shader.PropertyToID("_HighlightColor");

        // Root of the meshes to flash. Inactive children (other level views) are included.
        [SerializeField]
        private Transform modelRoot;

        // Alpha is the strength at the start of the flash
        [SerializeField]
        private Color highlightColor = new(1, 1, 1, 0.45f);

        [SerializeField]
        private float duration = 0.35f;

        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private CountdownTimer timer;

        private void Awake() {
            Assertion.NotNull(this.modelRoot);
            Assertion.IsTrue(this.duration > 0);

            // Gathered once, including inactive level views, so a level up still flashes
            this.renderers = this.modelRoot.GetComponentsInChildren<Renderer>(true);
            this.propertyBlock = new MaterialPropertyBlock();
            this.timer = new CountdownTimer(this.duration);

            this.enabled = false; // Only updates while flashing
        }

        public void Highlight() {
            this.timer.Reset(this.duration);
            this.enabled = true;
        }

        private void Update() {
            this.timer.Update();
            if (this.timer.HasElapsed()) {
                // Clearing the block restores batching with the rest of MAT_club
                SetPropertyBlock(null);
                this.enabled = false;
                return;
            }

            // Fades out, easing so the flash reads strongest right at the tap
            float remaining = 1 - this.timer.GetRatio();
            Color color = this.highlightColor;
            color.a *= remaining * remaining;

            this.propertyBlock.SetColor(HIGHLIGHT_COLOR, color);
            SetPropertyBlock(this.propertyBlock);
        }

        private void SetPropertyBlock(MaterialPropertyBlock block) {
            for (int i = 0; i < this.renderers.Length; ++i) {
                this.renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
