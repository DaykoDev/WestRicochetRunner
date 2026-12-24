using System;
using System.Collections.Generic;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Obstacles.Spawning;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Gameplay.Run;
using WestRicochet.Infrastructure.Ads;
using WestRicochet.StateMachine;
using WestRicochet.StateMachine.States;

namespace WestRicochet.Root
{
    public sealed class RunComposition : IDisposable
    {
        private readonly ObstacleFactory _obstacleFactory;
        private readonly RunRewardCollector _rewardCollector;

        public RunComposition(SceneReferences sceneReferences, MetaComposition meta, AdsService adsService)
        {
            _obstacleFactory = sceneReferences.ObstacleFactory;
            _rewardCollector = sceneReferences.RunRewardCollector;

            _obstacleFactory.Created += OnObstacleCreated;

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

            ProgressTracker = new RunProgressTracker(
                sceneReferences.BallPool,
                sceneReferences.RunRewardCollector,
                meta.Milestones);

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
                sceneReferences.RunRewardCollector,
                meta.Milestones);
        }

        public SecondChanceFlow SecondChance { get; }
        public RewardedMultiplierFlow VictoryMultiplier { get; }
        public RewardedCoinsFlow MenuCoins { get; }
        public FinalRewardRetryFlow FinalRewardRetry { get; }

        public BootstrapState BootstrapState { get; }
        public MainMenuState MainMenuState { get; }
        public RunState RunState { get; }
        public RunProgressTracker ProgressTracker { get; }
        public FinalRewardState FinalRewardState { get; }
        public VictoryState VictoryState { get; }
        public DefeatState DefeatState { get; }
        public PausedState PausedState { get; }

        public GameStateMachine StateMachine { get; }
        public GameFlow GameFlow { get; }

        public void Dispose()
        {
            if (_obstacleFactory != null)
            {
                _obstacleFactory.Created -= OnObstacleCreated;
            }

            ProgressTracker?.Dispose();
            GameFlow?.Dispose();
            FinalRewardRetry?.Dispose();

            SecondChance?.Dispose();
            VictoryMultiplier?.Dispose();
            MenuCoins?.Dispose();
        }

        private void OnObstacleCreated(Obstacle obstacle)
        {
            _rewardCollector.RegisterObstacle(obstacle);
        }
    }
}