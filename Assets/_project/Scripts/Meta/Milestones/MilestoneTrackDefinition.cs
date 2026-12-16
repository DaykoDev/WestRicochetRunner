using System;
using UnityEngine;

namespace WestRicochet.Meta.Milestones
{
    [Serializable]
    public sealed class MilestoneTrackDefinition
    {
        [SerializeField] private MilestoneType _type;

        [SerializeField, Min(1)] private int _firstTargetValue = 1;
        [SerializeField, Min(1)] private int _targetValueStep = 1;
        [SerializeField, Min(0)] private int _firstCoinReward;
        [SerializeField, Min(0)] private int _coinRewardStep;
        [SerializeField] private string _localizationKey;

        public MilestoneType Type => _type;

        public MilestoneDefinition CreateDefinition(int stage)
        {
            stage = Math.Max(0, stage);

            return new MilestoneDefinition(
                _type,
                stage,
                CalculateValue(
                    _firstTargetValue,
                    _targetValueStep,
                    stage),
                CalculateValue(
                    _firstCoinReward,
                    _coinRewardStep,
                    stage),
                _localizationKey);
        }

        private static int CalculateValue(int firstValue, int step, int stage)
        {
            long value =
                (long)firstValue +
                (long)step * stage;

            if (value >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)Math.Max(0, value);
        }
    }
}