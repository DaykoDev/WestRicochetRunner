using System;
using UnityEngine;

namespace WestRicochet.Meta.Milestones
{
    [Serializable]
    public sealed class MilestoneTrackDefinition
    {
        [SerializeField] private MilestoneType _type;

        [Header("Target")]
        [SerializeField, Min(1)] private int _firstTargetValue = 1;
        [SerializeField, Min(1)] private int _targetValueStep = 1;

        [Header("Coin Reward")]
        [SerializeField, Min(0)] private int _firstCoinReward;
        [SerializeField, Min(1f)] private float _coinRewardGrowth = 1.35f;
        [SerializeField, Min(1)] private int _coinRewardRoundingStep = 5;

        [SerializeField] private string _localizationKey;

        public MilestoneType Type => _type;

        public MilestoneDefinition CreateDefinition(int stage)
        {
            stage = Math.Max(0, stage);

            return new MilestoneDefinition(
                _type,
                stage,
                CalculateTargetValue(stage),
                CalculateCoinReward(stage),
                _localizationKey);
        }

        private int CalculateTargetValue(int stage)
        {
            long value =
                (long)_firstTargetValue +
                (long)_targetValueStep * stage;

            if (value >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)Math.Max(0, value);
        }

        private int CalculateCoinReward(int stage)
        {
            double reward =
                Math.Max(0, _firstCoinReward) *
                Math.Pow(
                    Math.Max(1f, _coinRewardGrowth),
                    stage);

            int roundingStep = Math.Max(
                1,
                _coinRewardRoundingStep);

            double roundedReward =
                Math.Ceiling(reward / roundingStep) *
                roundingStep;

            if (double.IsNaN(reward) || roundedReward >= int.MaxValue)
            {
                return int.MaxValue;
            }

            if (roundedReward <= 0d)
            {
                return 0;
            }

            return (int)roundedReward;
        }
    }
}