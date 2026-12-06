using UnityEngine;

namespace WestRicochet.UI
{
    public enum FinalRewardViewCategory
    {
        Small,
        Medium,
        Huge
    }

    public readonly struct FinalRewardViewData
    {
        public FinalRewardViewData(
            int amount,
            Color color,
            FinalRewardViewCategory category)
        {
            Amount = amount;
            Color = color;
            Category = category;
        }

        public int Amount { get; }
        public Color Color { get; }
        public FinalRewardViewCategory Category { get; }
    }
}