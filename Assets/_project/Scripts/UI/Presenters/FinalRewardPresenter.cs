using System;
using UnityEngine;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Gameplay.Rewards.FinalBonus;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Meta;
using WestRicochet.UI.Screens;

namespace WestRicochet.UI.Presenters
{
    public sealed class FinalRewardPresenter : IDisposable
    {
        private readonly FinalRewardScreen _screen;
        private readonly RunRewardCollector _rewardCollector;
        private readonly PlayerProgress _playerProgress;
        private readonly LevelEconomySettings _economySettings;
        private readonly FinalRewardWheelSettings _wheelSettings;
        private readonly FinalRewardRetryFlow _retryFlow;

        private FinalRewardData[] _rewards;

        private int _selectedIndex;
        private int _selectedReward;
        private int _accumulatedReward;

        private bool _isSpinning;
        private bool _isCompleted;

        public FinalRewardPresenter(
            FinalRewardScreen screen,
            RunRewardCollector rewardCollector,
            PlayerProgress playerProgress,
            LevelEconomySettings economySettings,
            FinalRewardWheelSettings wheelSettings,
            FinalRewardRetryFlow retryFlow)
        {
            _screen = screen;
            _rewardCollector = rewardCollector;
            _playerProgress = playerProgress;
            _economySettings = economySettings;
            _wheelSettings = wheelSettings;
            _retryFlow = retryFlow;

            _screen.SpinRequested += OnSpinRequested;
            _screen.AnimationCompleted += OnAnimationCompleted;
            _screen.ContinueRequested += OnContinueRequested;
            _screen.RetryRequested += OnRetryRequested;

            _retryFlow.RetryGranted += OnRetryGranted;
            _retryFlow.AvailabilityChanged += OnRetryAvailabilityChanged;
        }

        public event Action Completed;

        public void HandleStateEntered()
        {
            _isCompleted = false;
            _isSpinning = false;
            _accumulatedReward = 0;

            _retryFlow.Reset();

            int baseReward = _economySettings.GetCompletionReward(_playerProgress.CurrentLevel);

            _rewards = FinalRewardFactory.Create(baseReward);

            FinalRewardViewData[] viewData = new FinalRewardViewData[_rewards.Length];

            for (int i = 0; i < _rewards.Length; i++)
            {
                viewData[i] = CreateViewData(_rewards[i]);
            }

            SelectNextReward();

            if (_screen.Show(viewData))
            {
                return;
            }

            _isCompleted = true;
            Completed?.Invoke();
        }

        public void HandleStateExited()
        {
            _isCompleted = true;
            _isSpinning = false;

            _retryFlow.Cancel();
            _screen.Hide();

            _rewards = null;
        }

        public void Dispose()
        {
            _screen.SpinRequested -= OnSpinRequested;
            _screen.AnimationCompleted -= OnAnimationCompleted;
            _screen.ContinueRequested -= OnContinueRequested;
            _screen.RetryRequested -= OnRetryRequested;

            _retryFlow.RetryGranted -= OnRetryGranted;
            _retryFlow.AvailabilityChanged -= OnRetryAvailabilityChanged;
        }

        private void OnSpinRequested()
        {
            if (_isCompleted || _isSpinning)
            {
                return;
            }

            _isSpinning = true;

            _screen.Spin(_selectedIndex, GetPendingTotalReward());
        }

        private void OnAnimationCompleted()
        {
            if (_isCompleted || _isSpinning == false)
            {
                return;
            }

            _isSpinning = false;
            _accumulatedReward = GetPendingTotalReward();

            _rewardCollector.GrantFinalBonusReward(_selectedReward);

            _screen.ShowResultActions(_retryFlow.CanRequest);
        }

        private void OnContinueRequested()
        {
            if (_isCompleted || _isSpinning)
            {
                return;
            }

            _isCompleted = true;
            Completed?.Invoke();
        }

        private void OnRetryRequested()
        {
            if (_isCompleted ||
                _isSpinning ||
                _retryFlow.CanRequest == false)
            {
                return;
            }

            _retryFlow.Request();
        }

        private void OnRetryGranted()
        {
            if (_isCompleted ||
                _isSpinning ||
                _rewards == null ||
                _rewards.Length == 0)
            {
                return;
            }

            SelectNextReward();

            _isSpinning = true;

            _screen.SpinAgain(
                _selectedIndex,
                GetPendingTotalReward());
        }

        private void OnRetryAvailabilityChanged()
        {
            if (_isCompleted ||
                _isSpinning ||
                _retryFlow.IsRequestInFlight)
            {
                return;
            }

            _screen.ShowResultActions(
                _retryFlow.CanRequest);
        }

        private void SelectNextReward()
        {
            _selectedIndex = UnityEngine.Random.Range(0, _rewards.Length);

            FinalRewardData selectedRewardData = _rewards[_selectedIndex];

            _selectedReward = Mathf.Max(
                0,
                selectedRewardData.Amount);

            _retryFlow.PrepareOffer(selectedRewardData.Tier);
        }

        private int GetPendingTotalReward()
        {
            long total =
                (long)_accumulatedReward +
                _selectedReward;

            return total >= int.MaxValue
                ? int.MaxValue
                : (int)total;
        }

        private FinalRewardViewData CreateViewData(FinalRewardData reward)
        {
            FinalRewardViewCategory category = GetViewCategory(reward.Tier);

            Color color = _wheelSettings.GetSegmentColor(category);

            return new FinalRewardViewData(
                reward.Amount,
                color,
                category);
        }

        private static FinalRewardViewCategory GetViewCategory(FinalRewardTier tier)
        {
            switch (tier)
            {
                case FinalRewardTier.Small:
                    return FinalRewardViewCategory.Small;

                case FinalRewardTier.Huge:
                    return FinalRewardViewCategory.Huge;

                default:
                    return FinalRewardViewCategory.Medium;
            }
        }
    }
}