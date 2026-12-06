using System;
using UnityEngine;


namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentBiomeLayoutSettings
    {
        [Header("Ground")]
        [SerializeField, Min(0f)] private float _sideGroundWidth = 20f;

        [Header("Blocks")]
        [SerializeField, Min(3f)] private float _blockLength = 12f;
        [SerializeField, Min(2)] private int _minPropsPerBlock = 2;
        [SerializeField, Min(2)] private int _maxPropsPerBlock = 5;

        [Header("Placement")]
        [SerializeField, Range(0f, 0.45f)] private float _propJitter = 0.2f;
        [SerializeField, Min(0f)] private float _propTrackClearance = 1f;
        [SerializeField, Min(0f)] private float _propOuterMargin = 1f;
        [SerializeField, Min(0.1f)] private float _propBandWidth = 3f;
        [SerializeField] private float _propSurfaceOffset;

        [Header("Rotation And Scale")]
        [SerializeField] private bool _randomYaw = true;
        [SerializeField] private Vector2 _propScaleRange = new(0.9f, 1.1f);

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
    }
}