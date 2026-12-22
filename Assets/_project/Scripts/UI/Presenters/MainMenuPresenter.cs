using System;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Gameplay.Upgrades;
using WestRicochet.Meta;
using WestRicochet.UI.Screens;

namespace WestRicochet.UI.Presenters
{
    public class MainMenuPresenter : IDisposable
    {
        private readonly MainMenuScreen _screen;
        private readonly UpgradeService _upgradeService;
        private readonly RewardedCoinsFlow _coinsFlow;

        public MainMenuPresenter(MainMenuScreen screen, UpgradeService upgradeService, RewardedCoinsFlow coinsFlow)
        {
            _screen = screen;
            _upgradeService = upgradeService;
            _coinsFlow = coinsFlow;

            _screen.StartClicked += OnStartClicked;
            _screen.UpgradePurchaseRequested += OnUpgradePurchaseRequested;
            _screen.CoinsRewardClicked += OnCoinsRewardClicked;
            _screen.SettingsClicked += OnSettingsClicked;
            _screen.LeaderboardClicked += OnLeaderboardClicked;

            _upgradeService.LevelChanged += OnLevelChanged;
            _upgradeService.BalanceChanged += OnBalanceChanged;
            _upgradeService.UpgradeLevelChanged += OnUpgradeLevelChanged;

            _coinsFlow.AvailabilityChanged += OnCoinsRewardAvailabilityChanged;
        }

        public event Action StartRequested;
        public event Action SettingsRequested;
        public event Action LeaderboardRequested;
        public event Action Exited;

        public void HandleStateEntered()
        {
            _screen.Show();
            _screen.SetLevel(_upgradeService.CurrentLevel);

            RefreshWalletState();
            RefreshCoinsReward();
        }

        public void HandleStateExited()
        {
            _screen.Hide();
            Exited?.Invoke();
        }

        public void RefreshWalletState()
        {
            _screen.SetCoins(_upgradeService.Balance);
            RefreshAllUpgradeViews();
        }

        public void Dispose()
        {
            _screen.StartClicked -= OnStartClicked;
            _screen.UpgradePurchaseRequested -= OnUpgradePurchaseRequested;
            _screen.CoinsRewardClicked -= OnCoinsRewardClicked;
            _screen.SettingsClicked -= OnSettingsClicked;
            _screen.LeaderboardClicked -= OnLeaderboardClicked;

            _upgradeService.LevelChanged -= OnLevelChanged;
            _upgradeService.BalanceChanged -= OnBalanceChanged;
            _upgradeService.UpgradeLevelChanged -= OnUpgradeLevelChanged;

            _coinsFlow.AvailabilityChanged -= OnCoinsRewardAvailabilityChanged;
        }

        private void RefreshAllUpgradeViews()
        {
            RefreshUpgradeView(PermanentUpgradeType.StartBallCount);
            RefreshUpgradeView(PermanentUpgradeType.BallDamage);
            RefreshUpgradeView(PermanentUpgradeType.IncomeMultiplier);
            RefreshUpgradeView(PermanentUpgradeType.BounceCount);
        }

        private void RefreshUpgradeView(PermanentUpgradeType type)
        {
            bool isUnlocked = _upgradeService.IsUnlocked(type);

            _screen.SetUpgradeUnlocked(type, isUnlocked);

            if (isUnlocked == false)
            {
                return;
            }

            int level = _upgradeService.GetLevel(type);
            int maxLevel = _upgradeService.GetMaxLevel(type);
            int nextCost = _upgradeService.GetNextCost(type);
            bool canPurchase = _upgradeService.CanPurchase(type);

            _screen.SetUpgradeInfo(type, level, maxLevel, nextCost, canPurchase);
        }

        private void RefreshCoinsReward()
        {
            _screen.SetCoinsReward(_coinsFlow.CurrentReward, _coinsFlow.CanRequest);
        }

        private void OnUpgradePurchaseRequested(PermanentUpgradeType type)
        {
            _upgradeService.TryPurchase(type);
        }

        private void OnStartClicked()
        {
            StartRequested?.Invoke();
        }

        private void OnCoinsRewardClicked()
        {
            _coinsFlow.Request();
        }

        private void OnSettingsClicked()
        {
            SettingsRequested?.Invoke();
        }

        private void OnLeaderboardClicked()
        {
            LeaderboardRequested?.Invoke();
        }

        private void OnLevelChanged(int level)
        {
            _screen.SetLevel(level);
            RefreshCoinsReward();
        }

        private void OnUpgradeLevelChanged(PermanentUpgradeType type, int level)
        {
            RefreshUpgradeView(type);
        }

        private void OnBalanceChanged(int balance)
        {
            if (_screen.gameObject.activeSelf == false)
            {
                return;
            }

            RefreshWalletState();
        }

        private void OnCoinsRewardAvailabilityChanged()
        {
            RefreshCoinsReward();
        }
    }
}