using System;
using WestRicochet.Infrastructure.Ads;

namespace WestRicochet.Gameplay.Rewards.Flow
{
    public sealed class FinalRewardRetryFlow : RewardedFlowBase
    {
        private bool _isUsed;

        public FinalRewardRetryFlow(IRewardedAdsService adsService) : base(adsService)
        {
        }

        public event Action RetryGranted;

        public bool CanRequest => _isUsed == false && RequestInFlight == false;
        public bool IsRequestInFlight => RequestInFlight;

        public void Reset()
        {
            Cancel();

            _isUsed = false;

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

            NotifyAvailabilityChanged();
            RetryGranted?.Invoke();
        }
    }
}