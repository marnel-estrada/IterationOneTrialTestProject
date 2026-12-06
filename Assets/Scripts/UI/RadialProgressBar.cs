using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Radial progress bar driven by a filled Image. Set Progress (0 to 1) from code or the inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class RadialProgressBar : MonoBehaviour
    {
        [Tooltip("Image showing the fill. It is set to Filled / Radial 360 automatically.")]
        [SerializeField] private Image fillImage;

        [Range(0f, 1f)]
        [SerializeField] private float progress;

        [SerializeField] private Image.Origin360 fillOrigin = Image.Origin360.Top;

        [SerializeField] private bool clockwise = true;

        public float Progress
        {
            get => progress;
            set => SetProgress(value);
        }

        public void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, progress) && fillImage && Mathf.Approximately(fillImage.fillAmount, value))
            {
                return; // Skip redundant writes; setting fillAmount dirties the canvas mesh
            }

            progress = value;
            if (fillImage)
            {
                fillImage.fillAmount = progress;
            }
        }

        private void Awake()
        {
            ConfigureFillImage();
        }

        private void ConfigureFillImage()
        {
            if (!fillImage)
            {
                return;
            }

            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Radial360;
            fillImage.fillOrigin = (int)fillOrigin;
            fillImage.fillClockwise = clockwise;
            fillImage.fillAmount = progress;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Live preview while dragging the slider in the inspector
            ConfigureFillImage();
        }
#endif
    }
}
