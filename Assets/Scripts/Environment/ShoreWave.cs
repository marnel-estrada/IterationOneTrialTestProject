using Common;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Loops a foam strip towards the shore while fading it in and out, like a wave washing up.
    /// Several copies with different phases give a steady stream of waves.
    /// </summary>
    public class ShoreWave : MonoBehaviour {
        // World space movement over one wave, pointing towards the shore
        [SerializeField]
        private Vector3 travel = new(0, 0, -4);

        // Seconds per wave, picked at random each time the wave starts again
        [SerializeField]
        private float cycleDurationMin = 3.0f;

        [SerializeField]
        private float cycleDurationMax = 5.0f;

        // Where in the first cycle this copy starts, so copies don't move together
        [SerializeField, Range(0, 1)]
        private float phase;

        [SerializeField, Range(0, 1)]
        private float maxAlpha = 1.0f;

        // Added to the texture offset so copies don't show the same foam pattern
        [SerializeField]
        private Vector2 textureOffset;

        private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
        private static readonly int MAIN_TEX_ST_ID = Shader.PropertyToID("_MainTex_ST");

        private Renderer foamRenderer;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 startPosition;
        private Color baseColor;

        // How far through the current wave this strip is, 0 to 1
        private float progress;
        private float cycleDuration;

        private void Awake() {
            Assertion.IsTrue(this.cycleDurationMin > 0);
            Assertion.IsTrue(this.cycleDurationMin <= this.cycleDurationMax);

            this.progress = this.phase;
            this.cycleDuration = Random.Range(this.cycleDurationMin, this.cycleDurationMax);

            this.foamRenderer = this.GetRequiredComponent<Renderer>();
            this.startPosition = this.transform.position;

            Material material = this.foamRenderer.sharedMaterial;
            this.baseColor = material.GetColor(COLOR_ID);

            // Set once. Only the color changes per frame.
            Vector4 textureST = material.GetVector(MAIN_TEX_ST_ID);
            textureST.z += this.textureOffset.x;
            textureST.w += this.textureOffset.y;
            this.propertyBlock = new MaterialPropertyBlock();
            this.propertyBlock.SetVector(MAIN_TEX_ST_ID, textureST);
        }

        private void Update() {
            this.progress += Time.deltaTime / this.cycleDuration;
            if (this.progress >= 1.0f) {
                // The wave is fully faded out here, so the jump back and the new speed aren't visible.
                // Repeat instead of -1 in case a long frame skipped past more than one wave.
                this.progress = Mathf.Repeat(this.progress, 1.0f);
                this.cycleDuration = Random.Range(this.cycleDurationMin, this.cycleDurationMax);
            }

            float t = this.progress;

            // Fast at first, slowing as it reaches the shore
            float eased = 1 - (1 - t) * (1 - t);
            this.transform.position = this.startPosition + this.travel * eased;

            // Fades in, peaks midway and is fully faded out when it jumps back
            Color color = this.baseColor;
            color.a *= Mathf.Sin(t * Mathf.PI) * this.maxAlpha;
            this.propertyBlock.SetColor(COLOR_ID, color);
            this.foamRenderer.SetPropertyBlock(this.propertyBlock);
        }
    }
}
