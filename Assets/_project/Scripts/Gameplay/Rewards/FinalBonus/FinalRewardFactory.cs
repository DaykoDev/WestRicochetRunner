using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Rewards.FinalBonus
{
    public static class FinalRewardFactory
    {
        private const int DefaultRewardCount = 10;
        private const float SmallRewardShare = 0.2f;
        private const float HugeRewardShare = 0.1f;
        private const float SmallRewardMultiplier = 0.5f;
        private const float MediumRewardMultiplier = 2f;
        private const float HugeRewardMultiplier = 5f;
        private const int RewardRoundingStep = 10;

        public static FinalRewardData[] Create(int baseReward, int rewardCount)
        {
            int count = Mathf.Max(1, rewardCount);

            int smallCount = Mathf.Clamp(
                Mathf.RoundToInt(count * SmallRewardShare),
                0,
                count);

            int hugeCount = Mathf.Clamp(
                Mathf.RoundToInt(count * HugeRewardShare),
                0,
                count - smallCount);

            int mediumCount = count - smallCount - hugeCount;

            FinalRewardData[] segments = new FinalRewardData[count];

            int index = 0;

            index = FillSegments(
                segments,
                index,
                smallCount,
                CalculateReward(
                    baseReward,
                    SmallRewardMultiplier),
                FinalRewardTier.Small);

            index = FillSegments(
                segments,
                index,
                mediumCount,
                CalculateReward(
                    baseReward,
                    MediumRewardMultiplier),
                FinalRewardTier.Medium);

            FillSegments(
                segments,
                index,
                hugeCount,
                CalculateReward(
                    baseReward,
                    HugeRewardMultiplier),
                FinalRewardTier.Huge);

            Shuffle(segments);

            return segments;
        }

        public static FinalRewardData[] Create(int baseReward)
        {
            return Create(baseReward, DefaultRewardCount);
        }

        private static int FillSegments(
            FinalRewardData[] segments,
            int startIndex,
            int count,
            int reward,
            FinalRewardTier tier)
        {
            int endIndex = startIndex + count;

            for (int i = startIndex; i < endIndex; i++)
            {
                segments[i] = new FinalRewardData(reward, tier);
            }

            return endIndex;
        }

        private static void Shuffle(FinalRewardData[] segments)
        {
            for (int i = segments.Length - 1; i > 0; i--)
            {
                int randomIndex = UnityEngine.Random.Range(0, i + 1);

                FinalRewardData temporary = segments[i];

                segments[i] = segments[randomIndex];
                segments[randomIndex] = temporary;
            }
        }

        private static int CalculateReward(int baseReward, float multiplier)
        {
            double reward =
                Math.Max(0, baseReward) *
                (double)Mathf.Max(0f, multiplier);

            double roundedReward =
                Math.Ceiling(reward / RewardRoundingStep) *
                RewardRoundingStep;

            if (roundedReward >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)roundedReward;
        }
    }
}