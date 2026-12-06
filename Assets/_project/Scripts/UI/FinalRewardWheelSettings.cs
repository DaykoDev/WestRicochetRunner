using DG.Tweening;
using UnityEngine;
using TMPro;

namespace WestRicochet.UI
{
    [CreateAssetMenu(
        fileName = nameof(FinalRewardWheelSettings),
        menuName = "Game/UI/Final Reward Wheel Settings")]
    public sealed class FinalRewardWheelSettings :
        ScriptableObject
    {
        [Header("Segment Colors")]
        [SerializeField] private Color _smallSegmentColor = new(0.98f, 0.72f, 0.25f, 1f);
        [SerializeField] private Color _mediumSegmentColor = new(0.95f, 0.48f, 0.14f, 1f);
        [SerializeField] private Color _hugeSegmentColor = new(0.9f, 0.2f, 0.12f, 1f);

        [Header("Segments")]
        [SerializeField, Range(0f, 10f)] private float _segmentGapAngle = 2f;

        [SerializeField] private Color _separatorColor = new(0.25f, 0.09f, 0.03f, 1f);

        [Header("Reward Labels")]
        [SerializeField] private Color _rewardTextColor = Color.white;
        [SerializeField, Min(12f)] private float _rewardFontSize = 54f;
        [SerializeField, Min(1f)] private float _rewardFontSizeMin = 18f;
        [SerializeField] private TMP_FontAsset _rewardFont;
        [SerializeField] private FontStyles _rewardFontStyle = FontStyles.Bold;
        [SerializeField, Range(0f, 0.5f)] private float _labelRadiusRatio = 0.31f;
        [SerializeField, Range(0.05f, 1f)] private float _labelWidthRatio = 0.35f;
        [SerializeField, Min(0.1f)] private float _labelHeightRatio = 1.4f;
        [SerializeField, Min(1f)] private float _fallbackWheelDiameter = 500f;

        [Header("Spin")]
        [SerializeField, Min(1)] private int _fullTurns = 5;
        [SerializeField, Min(0.1f)] private float _spinDuration = 4f;
        [SerializeField] private Ease _spinEase = Ease.OutQuart;

        public Color RewardTextColor => _rewardTextColor;
        public float RewardFontSize => _rewardFontSize;
        public float RewardFontSizeMin => _rewardFontSizeMin;
        public TMP_FontAsset RewardFont => _rewardFont;
        public FontStyles RewardFontStyle => _rewardFontStyle;
        public float LabelRadiusRatio => _labelRadiusRatio;
        public float LabelWidthRatio => _labelWidthRatio;
        public float LabelHeightRatio => _labelHeightRatio;
        public float FallbackWheelDiameter => _fallbackWheelDiameter;
        public int FullTurns => _fullTurns;
        public float SpinDuration => _spinDuration;
        public Ease SpinEase => _spinEase;
        public float SegmentGapAngle => _segmentGapAngle;
        public Color SeparatorColor => _separatorColor;

        public Color GetSegmentColor(FinalRewardViewCategory category)
        {
            switch (category)
            {
                case FinalRewardViewCategory.Small:
                    return _smallSegmentColor;

                case FinalRewardViewCategory.Huge:
                    return _hugeSegmentColor;

                default:
                    return _mediumSegmentColor;
            }
        }
    }
}