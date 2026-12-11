using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentPropDefinition
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(1)] private int _minLevel = 1;
        [SerializeField, Min(1)] private int _selectionWeight = 1;

        [Header("Track Alignment")]
        [SerializeField] private float _facadeYawOffset;

        [Header("Placement")]
        [SerializeField] private bool _useBoundsForPlacement;

        [Header("Baked Bounds")]
        [SerializeField, HideInInspector] private Bounds _localBounds;
        [SerializeField, HideInInspector] private bool _hasLocalBounds;

        public GameObject Prefab => _prefab;
        public int SelectionWeight => _selectionWeight;
        public float FacadeYawOffset => _facadeYawOffset;
        public bool UseBoundsForPlacement => _useBoundsForPlacement;
        public Bounds LocalBounds => _localBounds;
        public bool HasLocalBounds => _hasLocalBounds;

        public bool IsAvailable(int level)
        {
            return _prefab != null &&
                level >= _minLevel &&
                _selectionWeight > 0 &&
                IsFinite(_facadeYawOffset) &&
                _hasLocalBounds;
        }

        public bool IsValid(out string error)
        {
            if (IsFinite(_facadeYawOffset) == false)
            {
                string propName = _prefab != null
                    ? _prefab.name
                    : "<missing prefab>";

                error = $"Prop '{propName}' has non-finite facade yaw offset.";

                return false;
            }

            error = string.Empty;
            return true;
        }

        public void ClampAndBake()
        {
            _minLevel = Mathf.Max(1, _minLevel);
            _selectionWeight = Mathf.Max(1, _selectionWeight);

            if (IsFinite(_facadeYawOffset) == false)
            {
                _facadeYawOffset = 0f;
            }

            BakeLocalBounds();
        }

        private void BakeLocalBounds()
        {
            _hasLocalBounds =
                EnvironmentBoundsUtility.TryGetPrefabLocalBounds(
                    _prefab,
                    out _localBounds);
        }

        private static bool IsFinite(float value)
        {
            return float.IsNaN(value) == false &&
                   float.IsInfinity(value) == false;
        }
    }
}