using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentEffectDefinition
    {
        [SerializeField] private string _name;
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(1)] private int _minLevel = 1;
        [SerializeField] private int _selectionWeight = 1;

        [Header("Placement")]
        [SerializeField] private bool _followTarget = true;
        [SerializeField] private Vector3 _targetOffset = new(0f, 10f, 10f);

        [Header("Lighting Override")]
        [SerializeField] private bool _overrideLighting;
        [SerializeField] private EnvironmentLightingSettings _lighting;

        public GameObject Prefab => _prefab;
        public int SelectionWeight => _selectionWeight;
        public bool FollowTarget => _followTarget;
        public Vector3 TargetOffset => _targetOffset;
        public bool OverrideLighting => _overrideLighting;
        public EnvironmentLightingSettings Lighting => _lighting;

        public bool IsAvailable(int level)
        {
            bool hasPrefab = _prefab != null;

            bool hasLighting = _overrideLighting && _lighting != null;

            return level >= _minLevel &&
                _selectionWeight > 0 &&
                (hasPrefab || hasLighting);
        }
    }
}