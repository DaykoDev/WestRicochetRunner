using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentLightingSettings
    {
        [SerializeField]
        private Color _color = new(1f, 0.95f, 0.85f, 1f);
        [SerializeField, Min(0f)] private float _intensity = 1f;

        public Color Color => _color;
        public float Intensity => _intensity;
    }
}