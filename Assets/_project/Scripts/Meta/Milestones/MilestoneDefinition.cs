using System;

namespace WestRicochet.Meta.Milestones
{
    public enum MilestoneType
    {
        Ricochets = 0,
        ObstaclesDestroyed = 1,
        LevelsCompleted = 2,
        CoinsCollected = 3
    }

    [Serializable]
    public sealed class MilestoneDefinition
    {
        public MilestoneDefinition(
            MilestoneType type,
            int stage,
            int targetValue,
            int coinReward,
            string localizationKey)
        {
            Type = type;
            Stage = stage;
            TargetValue = targetValue;
            CoinReward = coinReward;
            LocalizationKey = localizationKey;
        }

        public MilestoneType Type { get; }
        public int Stage { get; }
        public int TargetValue { get; }
        public int CoinReward { get; }
        public string LocalizationKey { get; }
    }
}