using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public sealed class SunLightingController : MonoBehaviour
    {
        [SerializeField] private Light _sun;

        private Color _defaultColor;
        private float _defaultIntensity;
        private bool _hasCapturedDefaults;

        private void Awake()
        {
            CaptureDefaults();
        }

        public void Apply(EnvironmentLightingSettings lighting)
        {
            if (_sun == null || lighting == null)
            {
                return;
            }

            CaptureDefaults();

            _sun.color = lighting.Color;
            _sun.intensity = lighting.Intensity;
        }

        public void Restore()
        {
            if (_sun == null || _hasCapturedDefaults == false)
            {
                return;
            }

            _sun.color = _defaultColor;
            _sun.intensity = _defaultIntensity;
        }

        private void CaptureDefaults()
        {
            if (_sun == null || _hasCapturedDefaults)
            {
                return;
            }

            _defaultColor = _sun.color;
            _defaultIntensity = _sun.intensity;
            _hasCapturedDefaults = true;
        }
    }
}