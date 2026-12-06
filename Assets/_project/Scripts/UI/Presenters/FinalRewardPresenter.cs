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

        private int _selectedIndex;
        private int _selectedReward;
        private bool _isCompleted;

        public FinalRewardPresenter(
            FinalRewardScreen screen,
            RunRewardCollector rewardCollector,
            PlayerProgress playerProgress,
            LevelEconomySettings economySettings,
            FinalRewardWheelSettings wheelSettings)
        {
            _screen = screen;
            _rewardCollector = rewardCollector;
            _playerProgress = playerProgress;
            _economySettings = economySettings;
            _wheelSettings = wheelSettings;

            _screen.SpinRequested += OnSpinRequested;
            _screen.AnimationCompleted += OnAnimationCompleted;
        }

        public event Action Completed;

        public void HandleStateEntered()
        {
            _isCompleted = false;

            int baseReward = _economySettings.GetCompletionReward(_playerProgress.CurrentLevel);

            FinalRewardData[] rewards = FinalRewardFactory.Create(baseReward);

            FinalRewardViewData[] viewData = new FinalRewardViewData[rewards.Length];

            for (int i = 0; i < rewards.Length; i++)
            {
                viewData[i] = CreateViewData(rewards[i]);
            }

            _selectedIndex = UnityEngine.Random.Range(0, rewards.Length);
            _selectedReward = Mathf.Max(0, rewards[_selectedIndex].Amount);

            if (_screen.Show(viewData) == false)
            {
                _isCompleted = true;
                Completed?.Invoke();
            }
        }

        public void HandleStateExited()
        {
            _screen.Hide();
        }

        public void Dispose()
        {
            _screen.SpinRequested -= OnSpinRequested;
            _screen.AnimationCompleted -= OnAnimationCompleted;
        }

        private void OnSpinRequested()
        {
            if (_isCompleted)
            {
                return;
            }

            _screen.Spin(_selectedIndex);
        }

        private void OnAnimationCompleted()
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;

            _rewardCollector.GrantFinalBonusReward(_selectedReward);

            Completed?.Invoke();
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