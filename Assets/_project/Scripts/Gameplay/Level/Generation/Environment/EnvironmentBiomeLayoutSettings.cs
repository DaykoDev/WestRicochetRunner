using System;
using UnityEngine;


namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentBiomeLayoutSettings
    {
        private const float MinScale = 0.01f;
        private const float MinBlockLength = 3f;
        private const float MinPropBandWidth = 0.1f;
        private const float MaxPropJitter = 0.45f;

        [Header("Ground")]
        [SerializeField, Min(0f)] private float _sideGroundWidth = 20f;

        [Header("Blocks")]
        [SerializeField, Min(3f)] private float _blockLength = 12f;
        [SerializeField, Min(0)] private int _minPropsPerBlock = 2;
        [SerializeField, Min(0)] private int _maxPropsPerBlock = 5;

        [Header("Placement")]
        [SerializeField, Range(0f, MaxPropJitter)] private float _propJitter = 0.2f;
        [SerializeField, Min(0f)] private float _propTrackClearance = 1f;
        [SerializeField, Min(0f)] private float _propOuterMargin = 1f;
        [SerializeField, Min(MinPropBandWidth)] private float _propBandWidth = 3f;
        [SerializeField] private float _propSurfaceOffset;

        [Header("Rotation And Scale")]
        [SerializeField] private bool _randomYaw = true;
        [SerializeField] private Vector2 _propScaleRange = new(0.9f, 1.1f);

        [Header("Track Alignment")]
        [SerializeField] private bool _faceTrack;
        [SerializeField] private bool _useBoundsForPlacement;

        [Header("Overlap Prevention")]
        [SerializeField, Min(0f)] private float _propSpacing = 0.25f;
        [SerializeField, Min(1)] private int _maxPlacementAttempts = 8;

        public float SideGroundWidth => _sideGroundWidth;
        public float BlockLength => _blockLength;
        public int MinPropsPerBlock => _minPropsPerBlock;
        public int MaxPropsPerBlock => _maxPropsPerBlock;
        public float PropJitter => _propJitter;
        public float PropTrackClearance => _propTrackClearance;
        public float PropOuterMargin => _propOuterMargin;
        public float PropBandWidth => _propBandWidth;
        public float PropSurfaceOffset => _propSurfaceOffset;
        public bool RandomYaw => _randomYaw;
        public Vector2 PropScaleRange => _propScaleRange;
        public bool FaceTrack => _faceTrack;
        public bool UseBoundsForPlacement => _useBoundsForPlacement;
        public float PropSpacing => _propSpacing;
        public int MaxPlacementAttempts => _maxPlacementAttempts;

        public bool IsValid(float trackWidth, out string error)
        {
            if (IsPositiveFinite(trackWidth) == false)
            {
                error = "Track width must be positive and finite.";
                return false;
            }

            if (IsPositiveFinite(_blockLength) == false)
            {
                error = "Block length must be positive and finite.";
                return false;
            }

            if (IsPositiveFinite(_propBandWidth) == false)
            {
                error = "Prop band width must be positive and finite.";
                return false;
            }

            if (IsNonNegativeFinite(_sideGroundWidth) == false)
            {
                error = "Side ground width must be non-negative and finite.";
                return false;
            }

            if (IsFinite(_propSurfaceOffset) == false)
            {
                error = "Prop surface offset must be finite.";
                return false;
            }

            if (IsNonNegativeFinite(_propJitter) == false ||
                _propJitter > MaxPropJitter)
            {
                error =
                    $"Prop jitter must be finite and between 0 and {MaxPropJitter}.";

                return false;
            }

            if (IsNonNegativeFinite(_propTrackClearance) == false)
            {
                error =
                    "Prop track clearance must be non-negative and finite.";

                return false;
            }

            if (IsNonNegativeFinite(_propOuterMargin) == false)
            {
                error =
                    "Prop outer margin must be non-negative and finite.";

                return false;
            }

            if (IsNonNegativeFinite(_propSpacing) == false)
            {
                error = "Prop spacing must be non-negative and finite.";

                return false;
            }

            if (_minPropsPerBlock < 0 || _maxPropsPerBlock < _minPropsPerBlock)
            {
                error =
                    "Prop counts must be non-negative, " +
                    "and max count must be greater than or equal to min count.";

                return false;
            }

            if (_maxPlacementAttempts < 1)
            {
                error = "Max placement attempts must be at least 1.";
                return false;
            }

            if (IsPositiveFinite(_propScaleRange.x) == false ||
                IsPositiveFinite(_propScaleRange.y) == false ||
                _propScaleRange.y < _propScaleRange.x)
            {
                error =
                    "Prop scale range must be positive, " +
                    "finite and ordered.";

                return false;
            }

            error = string.Empty;
            return true;
        }

        public void ClampValues()
        {
            _sideGroundWidth = NonNegativeOrDefault(
                _sideGroundWidth,
                0f);

            _blockLength = PositiveOrDefault(
                _blockLength,
                MinBlockLength);

            _propBandWidth = PositiveOrDefault(
                _propBandWidth,
                MinPropBandWidth);

            _propJitter = Mathf.Clamp(
                FiniteOrDefault(_propJitter, 0f),
                0f,
                MaxPropJitter);

            _propTrackClearance = NonNegativeOrDefault(
                _propTrackClearance,
                0f);

            _propOuterMargin = NonNegativeOrDefault(
                _propOuterMargin,
                0f);

            _propSurfaceOffset = FiniteOrDefault(
                _propSurfaceOffset,
                0f);

            _propSpacing = NonNegativeOrDefault(
                _propSpacing,
                0f);

            _minPropsPerBlock = Mathf.Max(
                0,
                _minPropsPerBlock);

            _maxPropsPerBlock = Mathf.Max(
                _minPropsPerBlock,
                _maxPropsPerBlock);

            _propScaleRange.x = PositiveOrDefault(
                _propScaleRange.x,
                MinScale);

            _propScaleRange.y = PositiveOrDefault(
                _propScaleRange.y,
                _propScaleRange.x);

            _propScaleRange.x = Mathf.Max(
                MinScale,
                _propScaleRange.x);

            _propScaleRange.y = Mathf.Max(
                _propScaleRange.x,
                _propScaleRange.y);

            _maxPlacementAttempts = Mathf.Max(
                1,
                _maxPlacementAttempts);
        }

        private static float FiniteOrDefault(
            float value,
            float fallback)
        {
            return IsFinite(value) ? value : fallback;
        }

        private static float PositiveOrDefault(
            float value,
            float fallback)
        {
            return IsPositiveFinite(value) ? value : fallback;
        }

        private static float NonNegativeOrDefault(
            float value,
            float fallback)
        {
            return IsNonNegativeFinite(value) ? value : fallback;
        }

        private static bool IsFinite(float value)
        {
            return float.IsNaN(value) == false &&
                   float.IsInfinity(value) == false;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && IsFinite(value);
        }

        private static bool IsNonNegativeFinite(float value)
        {
            return value >= 0f && IsFinite(value);
        }
    }
}