using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentBounceSettings
    {
        private const float MaxAmplitude = 0.95f;

        [SerializeField, Min(0f)]
        private float _cyclesPerSecond = 0.8f;

        [SerializeField, Range(0f, MaxAmplitude)]
        private float _verticalAmplitude = 0.45f;

        [SerializeField, Range(0f, MaxAmplitude)]
        private float _horizontalAmplitude = 0.2f;

        public float CyclesPerSecond => _cyclesPerSecond;
        public float VerticalAmplitude => _verticalAmplitude;
        public float HorizontalAmplitude => _horizontalAmplitude;
        public float MaxHorizontalScale => 1f + _horizontalAmplitude;

        public void ClampValues()
        {
            _cyclesPerSecond = Mathf.Max(
                0f,
                FiniteOrDefault(_cyclesPerSecond, 0f));

            _verticalAmplitude = Mathf.Clamp(
                FiniteOrDefault(_verticalAmplitude, 0f),
                0f,
                MaxAmplitude);

            _horizontalAmplitude = Mathf.Clamp(
                FiniteOrDefault(_horizontalAmplitude, 0f),
                0f,
                MaxAmplitude);
        }

        private static float FiniteOrDefault(
            float value,
            float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? fallback
                : value;
        }
    }
}