namespace WestRicochet.Gameplay.Rewards.FinalBonus
{
    public enum FinalRewardTier
    {
        Small,
        Medium,
        Huge
    }

    public readonly struct FinalRewardData
    {
        public FinalRewardData(int amount, FinalRewardTier tier)
        {
            Amount = amount;
            Tier = tier;
        }

        public int Amount { get; }
        public FinalRewardTier Tier { get; }
    }
}