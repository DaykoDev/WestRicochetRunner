using System;
using WestRicochet.Infrastructure.Leaderboard;
using WestRicochet.UI.Presenters;

namespace WestRicochet.Root
{
    public sealed class UiComposition : IDisposable
    {
        public UiComposition(
            SceneReferences sceneReferences,
            MetaComposition meta,
            RunComposition run,
            ILeaderboardService leaderboardService)
        {
            MainMenu = new MainMenuPresenter(
                sceneReferences.MainMenuScreen,
                meta.Upgrades,
                run.MenuCoins);

            Milestones = new MilestonesPresenter(
                sceneReferences.MainMenuScreen,
                sceneReferences.MilestonesScreen,
                meta.Milestones,
                MainMenu);

            Customization = new CustomizationPresenter(
                sceneReferences.MainMenuScreen,
                sceneReferences.CustomizationScreen,
                meta.Skins,
                sceneReferences.RevolverSkinApplier,
                sceneReferences.CustomizationCamera,
                MainMenu);

            Run = new RunPresenter(
                sceneReferences.RunScreen,
                sceneReferences.PlayerHealth,
                meta.Progress,
                sceneReferences.RunRewardCollector,
                sceneReferences.TrackScroller,
                sceneReferences.LevelGenerator,
                sceneReferences.BallQueue);

            FinalReward = new FinalRewardPresenter(
                sceneReferences.FinalRewardScreen,
                sceneReferences.RunRewardCollector,
                meta.Progress,
                sceneReferences.LevelEconomySettings,
                sceneReferences.FinalRewardWheelSettings,
                run.FinalRewardRetry);

            Victory = new VictoryPresenter(
                sceneReferences.VictoryScreen,
                sceneReferences.RunRewardCollector,
                run.VictoryMultiplier,
                meta.Wallet);

            Defeat = new DefeatPresenter(
                sceneReferences.DefeatScreen,
                run.SecondChance);

            Settings = new SettingsPresenter(
                sceneReferences.SettingsScreen,
                meta.Settings);

            Leaderboard = new LeaderboardPresenter(sceneReferences.LeaderboardScreen, leaderboardService);
        }

        public MainMenuPresenter MainMenu { get; }
        public MilestonesPresenter Milestones { get; }
        public CustomizationPresenter Customization { get; }
        public RunPresenter Run { get; }
        public FinalRewardPresenter FinalReward { get; }
        public VictoryPresenter Victory { get; }
        public DefeatPresenter Defeat { get; }
        public SettingsPresenter Settings { get; }
        public LeaderboardPresenter Leaderboard { get; }

        public void Dispose()
        {
            Leaderboard.Dispose();
            Settings.Dispose();
            Defeat.Dispose();
            FinalReward.Dispose();
            Victory.Dispose();
            Run.Dispose();
            Customization.Dispose();
            Milestones.Dispose();
            MainMenu.Dispose();
        }
    }
}