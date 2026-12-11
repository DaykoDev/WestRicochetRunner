using System;
using System.Collections.Generic;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Gameplay.Run;
using WestRicochet.Infrastructure.Ads;
using WestRicochet.StateMachine;
using WestRicochet.StateMachine.States;

namespace WestRicochet.Root
{
    public sealed class RunComposition : IDisposable
    {
        public RunComposition(SceneReferences sceneReferences, MetaComposition meta, AdsService adsService)
        {
            SecondChance = new SecondChanceFlow(
                adsService,
                sceneReferences.ObstacleAreaReleaser,
                sceneReferences.Player,
                sceneReferences.PlayerHealth,
                sceneReferences.AdsConfig.SecondChanceClearRadius);

            VictoryMultiplier = new RewardedMultiplierFlow(
                adsService,
                meta.Wallet,
                sceneReferences.RunRewardCollector,
                sceneReferences.AdsConfig.VictoryCoinsMultiplier);

            MenuCoins = new RewardedCoinsFlow(
                adsService,
                meta.Wallet,
                meta.Progress,
                sceneReferences.LevelEconomySettings);

            FinalRewardRetry = new FinalRewardRetryFlow(adsService);

            BootstrapState = new BootstrapState();
            RunState = new RunState(
                meta.Progress,
                sceneReferences.Player,
                sceneReferences.PlayerHealth,
                sceneReferences.LevelGenerator,
                sceneReferences.TrackScroller,
                meta.Upgrades,
                sceneReferences.RunRewardCollector);

            FinalRewardState = new FinalRewardState();

            MainMenuState = new MainMenuState(RunState, meta.Upgrades);

            VictoryState = new VictoryState();
            DefeatState = new DefeatState();
            PausedState = new PausedState();

            List<IState> states = new()
            {
                BootstrapState,
                MainMenuState,
                RunState,
                FinalRewardState,
                VictoryState,
                DefeatState,
                PausedState
            };

            StateMachine = new GameStateMachine(states);

            GameFlow = new GameFlow(
                StateMachine,
                meta.Progress,
                sceneReferences.PlayerHealth,
                sceneReferences.LevelGenerator,
                RunState,
                SecondChance,
                adsService,
                meta.Wallet,
                sceneReferences.RunRewardCollector);
        }

        public SecondChanceFlow SecondChance { get; }
        public RewardedMultiplierFlow VictoryMultiplier { get; }
        public RewardedCoinsFlow MenuCoins { get; }
        public FinalRewardRetryFlow FinalRewardRetry { get; }

        public BootstrapState BootstrapState { get; }
        public MainMenuState MainMenuState { get; }
        public RunState RunState { get; }
        public FinalRewardState FinalRewardState { get; }
        public VictoryState VictoryState { get; }
        public DefeatState DefeatState { get; }
        public PausedState PausedState { get; }

        public GameStateMachine StateMachine { get; }
        public GameFlow GameFlow { get; }

        public void Dispose()
        {
            GameFlow?.Dispose();
            FinalRewardRetry?.Dispose();

            SecondChance?.Dispose();
            VictoryMultiplier?.Dispose();
            MenuCoins?.Dispose();
        }
    }
}