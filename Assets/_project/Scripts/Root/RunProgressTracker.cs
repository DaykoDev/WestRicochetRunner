using System;
using WestRicochet.Gameplay.Balls.Shooting;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Meta.Milestones;

namespace WestRicochet.Root
{
    public sealed class RunProgressTracker : IDisposable
    {
        private readonly BallPool _ballPool;
        private readonly RunRewardCollector _rewardCollector;
        private readonly MilestoneService _milestones;

        public RunProgressTracker(
            BallPool ballPool,
            RunRewardCollector rewardCollector,
            MilestoneService milestones)
        {
            _ballPool = ballPool;
            _rewardCollector = rewardCollector;
            _milestones = milestones;

            _ballPool.Ricocheted += OnRicocheted;
            _rewardCollector.ObstacleDestroyed += OnObstacleDestroyed;
            _rewardCollector.GameplayCoinsCollected += OnCoinsCollected;
        }

        public void Dispose()
        {
            _ballPool.Ricocheted -= OnRicocheted;
            _rewardCollector.ObstacleDestroyed -= OnObstacleDestroyed;
            _rewardCollector.GameplayCoinsCollected -= OnCoinsCollected;
        }

        private void OnRicocheted()
        {
            _milestones.AddProgress(MilestoneType.Ricochets, 1);
        }

        private void OnObstacleDestroyed()
        {
            _milestones.AddProgress(
                MilestoneType.ObstaclesDestroyed,
                1);
        }

        private void OnCoinsCollected(int amount)
        {
            _milestones.AddProgress(
                MilestoneType.CoinsCollected,
                amount);
        }
    }
}