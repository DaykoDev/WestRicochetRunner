using System;
using WestRicochet.Gameplay.Rewards.FinalBonus;
using WestRicochet.Infrastructure.Ads;

namespace WestRicochet.Gameplay.Rewards.Flow
{
    public sealed class FinalRewardRetryFlow : RewardedFlowBase
    {
        private bool _isUsed;
        private bool _isOffered;

        public FinalRewardRetryFlow(IRewardedAdsService adsService) : base(adsService)
        {
        }

        public event Action RetryGranted;

        public bool CanRequest => _isUsed == false && _isOffered && RequestInFlight == false;
        public bool IsRequestInFlight => RequestInFlight;

        public void Reset()
        {
            Cancel();

            _isUsed = false;
            _isOffered = false;

            NotifyAvailabilityChanged();
        }

        public void PrepareOffer(FinalRewardTier rewardTier)
        {
            _isOffered =
                _isUsed == false &&
                ShouldOffer(rewardTier);

            NotifyAvailabilityChanged();
        }

        public void Request()
        {
            if (CanRequest == false)
            {
                return;
            }

            StartRequest(AdsPlacements.FinalRewardRetry);
        }

        protected override void HandleRewarded()
        {
            _isUsed = true;
            _isOffered = false;

            NotifyAvailabilityChanged();
            RetryGranted?.Invoke();
        }

        private static bool ShouldOffer(FinalRewardTier rewardTier)
        {
            switch (rewardTier)
            {
                case FinalRewardTier.Small:
                    return true;

                case FinalRewardTier.Medium:
                    return UnityEngine.Random.Range(0, 2) == 0;

                case FinalRewardTier.Huge:
                    return false;

                default:
                    return false;
            }
        }
    }
}