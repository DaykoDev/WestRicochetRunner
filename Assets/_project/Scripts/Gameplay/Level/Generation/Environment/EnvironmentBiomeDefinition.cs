using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentBiomeDefinition
    {
        [SerializeField] private string _name;
        [SerializeField, Min(1)] private int _minLevel = 1;
        
        [SerializeField] private EnvironmentPropDefinition[] _props;

        [SerializeField] private EnvironmentBiomeLayoutSettings _layout;

        [Header("Floor")]
        [SerializeField] private Material _floorMaterial;

        [Header("Track")]
        [SerializeField] private Material _trackMaterial;
        [SerializeField] private Material _curbMaterial;

        [Header("Lighting")]
        [SerializeField] private bool _overrideLighting;
        [SerializeField] private EnvironmentLightingSettings _lighting;

        public string Name => _name;
        public int MinLevel => _minLevel;
        public EnvironmentPropDefinition[] Props => _props;

        public EnvironmentBiomeLayoutSettings Layout => _layout;

        public Material FloorMaterial => _floorMaterial;

        public Material TrackMaterial => _trackMaterial;
        public Material CurbMaterial => _curbMaterial;

        public bool OverrideLighting => _overrideLighting;
        public EnvironmentLightingSettings Lighting => _lighting;

        public bool IsUnlocked(int level)
        {
            return level >= _minLevel;
        }

        public bool IsValid(
            EnvironmentGenerationSettings settings,
            out string error)
        {
            if (_floorMaterial == null)
            {
                error = "Floor material is missing.";
                return false;
            }

            if (_trackMaterial == null)
            {
                error = "Track material is missing.";
                return false;
            }

            if (_curbMaterial == null)
            {
                error = "Curb material is missing.";
                return false;
            }

            if (_layout == null)
            {
                error = "Layout settings are missing.";
                return false;
            }

            if (_layout.IsValid(settings.TrackWidth, out error) == false)
            {
                return false;
            }

            if (_props != null)
            {
                foreach (EnvironmentPropDefinition prop in _props)
                {
                    if (prop != null && prop.IsValid(out error) == false)
                    {
                        return false;
                    }
                }
            }

            error = string.Empty;
            return true;
        }

        public void ClampAndBake()
        {
            _minLevel = Mathf.Max(1, _minLevel);
            _layout?.ClampValues();

            if (_props == null)
            {
                return;
            }

            foreach (EnvironmentPropDefinition prop in _props)
            {
                prop?.ClampAndBake();
            }
        }
    }
}