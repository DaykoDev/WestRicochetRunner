using System;
using UnityEngine;

namespace WestRicochet.Infrastructure.Persistence
{
    [Serializable]
    public sealed class PlayerSaveData
    {
        public long SaveRevision;

        public int CurrentLevel = 1;
        public int CurrentLevelSeed;
        public int Coins;

        public int StartBallCountUpgradeLevel;
        public int BallDamageUpgradeLevel;
        public int IncomeMultiplierUpgradeLevel;
        public int BounceCountUpgradeLevel;

        public bool TutorialCompleted;

        public int BestCompletedLevel;
        public int MenuCoinsRewardClaimedLevel;

        [Header("Milestones")]
        public int[] TotalMilestoneProgress;
        public int[] ClaimedMilestoneStages;

        [Header("Customization")]
        public string[] PurchasedSkinIds;
        public string SelectedRevolverSkinId;

        public bool SoundEnabled = true;
        public bool MusicEnabled = true;
        public float SoundVolume = 1f;
        public float MusicVolume = 1f;
    }
}