using DG.Tweening;
using System;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Infrastructure;
using WestRicochet.Infrastructure.Persistence;
using WestRicochet.Meta;
using WestRicochet.Meta.Customization;
using WestRicochet.Meta.Milestones;
using WestRicochet.StateMachine.States;

namespace WestRicochet.Root
{
    public sealed class ProgressSaver : IDisposable
    {
        private const float SettingsSaveDelay = 0.3f;

        private readonly SaveService _saveService;
        private readonly PlayerProgress _playerProgress;
        private readonly Wallet _wallet;
        private readonly SettingsService _settingsService;
        private readonly MainMenuState _mainMenuState;
        private readonly RunState _runState;
        private readonly RewardedCoinsFlow _coinsFlow;
        private readonly RewardedMultiplierFlow _multiplierFlow;
        private readonly MilestoneService _milestones;
        private readonly RevolverSkinService _skins;

        private bool _isDisposed;
        private Tween _settingsSaveTween;

        public ProgressSaver(
            SaveService saveService,
            PlayerProgress playerProgress,
            Wallet wallet,
            SettingsService settingsService,
            MainMenuState mainMenuState,
            RunState runState,
            RewardedCoinsFlow coinsFlow,
            RewardedMultiplierFlow multiplierFlow,
            MilestoneService milestones,
            RevolverSkinService skins)
        {
            _saveService = saveService;
            _playerProgress = playerProgress;
            _wallet = wallet;
            _settingsService = settingsService;
            _mainMenuState = mainMenuState;
            _runState = runState;
            _coinsFlow = coinsFlow;
            _multiplierFlow = multiplierFlow;
            _milestones = milestones;
            _skins = skins;

            Subscribe();
        }

        public void SaveAndFlush()
        {
            if (_isDisposed)
            {
                return;
            }

            PlayerSaveData data = CreateSaveData();

            _saveService.Save(data);
            _saveService.Flush();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            bool hasPendingSave = _settingsSaveTween != null;

            _settingsSaveTween?.Kill();
            _settingsSaveTween = null;

            Unsubscribe();

            if (hasPendingSave)
            {
                SaveAndFlush();
            }

            _isDisposed = true;
        }

        private void Subscribe()
        {
            _playerProgress.LevelChanged += OnProgressChanged;
            _playerProgress.UpgradeLevelChanged += OnUpgradeLevelChanged;
            _playerProgress.TutorialCompleted += OnTutorialCompleted;

            _settingsService.SoundVolumeChanged += OnVolumeChanged;
            _settingsService.MusicVolumeChanged += OnVolumeChanged;
            _settingsService.SoundEnabledChanged += OnSettingChanged;
            _settingsService.MusicEnabledChanged += OnSettingChanged;

            _runState.RunFailed += OnRunLost;
            _mainMenuState.Entered += OnMainMenuEntered;

            _coinsFlow.RewardGranted += OnCriticalSaveRequested;
            _multiplierFlow.BonusGranted += OnVictoryBonusGranted;

            _milestones.RewardClaimed += OnCriticalSaveRequested;
            _skins.Purchased += OnCriticalSaveRequested;
            _skins.SelectionChanged += OnSaveRequested;
        }

        private void Unsubscribe()
        {
            _playerProgress.LevelChanged -= OnProgressChanged;
            _playerProgress.UpgradeLevelChanged -= OnUpgradeLevelChanged;
            _playerProgress.TutorialCompleted -= OnTutorialCompleted;

            _settingsService.SoundVolumeChanged -= OnVolumeChanged;
            _settingsService.MusicVolumeChanged -= OnVolumeChanged;
            _settingsService.SoundEnabledChanged -= OnSettingChanged;
            _settingsService.MusicEnabledChanged -= OnSettingChanged;

            _runState.RunFailed -= OnRunLost;
            _mainMenuState.Entered -= OnMainMenuEntered;

            _coinsFlow.RewardGranted -= OnCriticalSaveRequested;
            _multiplierFlow.BonusGranted -= OnVictoryBonusGranted;

            _milestones.RewardClaimed -= OnCriticalSaveRequested;
            _skins.Purchased -= OnCriticalSaveRequested;
            _skins.SelectionChanged -= OnSaveRequested;
        }

        private void SaveAndScheduleFlush()
        {
            if (_isDisposed)
            {
                return;
            }

            PlayerSaveData data = CreateSaveData();

            _saveService.Save(data);
            _saveService.ScheduleFlush();
        }

        private PlayerSaveData CreateSaveData()
        {
            PlayerSaveData data = _playerProgress.CreateSaveData(_wallet.Balance);

            data.SoundEnabled = _settingsService.SoundEnabled;
            data.MusicEnabled = _settingsService.MusicEnabled;
            data.SoundVolume = _settingsService.SoundVolume;
            data.MusicVolume = _settingsService.MusicVolume;

            _milestones.WriteTo(data);
            _skins.WriteTo(data);

            return data;
        }

        private void OnProgressChanged(int _)
        {
            SaveAndFlush();
        }

        private void OnUpgradeLevelChanged(PermanentUpgradeType type, int level)
        {
            SaveAndFlush();
        }

        private void OnTutorialCompleted()
        {
            SaveAndFlush();
        }

        private void OnVolumeChanged(float _)
        {
            ScheduleSettingsSave();
        }

        private void ScheduleSettingsSave()
        {
            _settingsSaveTween?.Kill();

            _settingsSaveTween = DOVirtual.DelayedCall(
                    SettingsSaveDelay,
                    () =>
                    {
                        _settingsSaveTween = null;
                        SaveAndFlush();
                    })
                .SetUpdate(true);
        }

        private void OnSettingChanged(bool _)
        {
            SaveAndFlush();
        }

        private void OnRunLost()
        {
            SaveAndFlush();
        }

        private void OnMainMenuEntered()
        {
            SaveAndFlush();
        }

        private void OnVictoryBonusGranted(int _)
        {
            SaveAndFlush();
        }

        private void OnCriticalSaveRequested()
        {
            SaveAndFlush();
        }

        private void OnSaveRequested()
        {
            SaveAndScheduleFlush();
        }
    }
}