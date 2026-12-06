using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentBiomeDefinition
    {
        [SerializeField] private string _name;
        [SerializeField, Min(1)] private int _minLevel = 1;
        [SerializeField] private Material _floorMaterial;
        [SerializeField] private EnvironmentPropDefinition[] _props;

        [SerializeField] private EnvironmentBiomeLayoutSettings _layout;

        [Header("Lighting")]
        [SerializeField] private bool _overrideLighting;
        [SerializeField] private EnvironmentLightingSettings _lighting;

        public string Name => _name;
        public int MinLevel => _minLevel;
        public Material FloorMaterial => _floorMaterial;
        public EnvironmentPropDefinition[] Props => _props;

        public EnvironmentBiomeLayoutSettings Layout => _layout;

        public bool OverrideLighting => _overrideLighting;
        public EnvironmentLightingSettings Lighting => _lighting;

        public bool IsUnlocked(int level)
        {
            return level >= _minLevel;
        }
    }
}