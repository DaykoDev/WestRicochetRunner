using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Player.Shooting;
using WestRicochet.Gameplay.Run;

namespace WestRicochet.Gameplay.Balls.Shooting
{
    public class BallLauncher : MonoBehaviour
    {
        private const int SingleWieldCapacityMultiplier = 1;
        private const int DualWieldCapacityMultiplier = 2;

        private const int PrimaryRevolverIndex = 0;
        private const int SecondaryRevolverIndex = 1;

        [Header("References")]
        [SerializeField] private BallQueue _ballQueue;
        [SerializeField] private PlayerAimer _playerAimer;

        [Header("Base Stats")]
        [SerializeField] private BallStats _ballStats;

        [Header("Explosive Balls")]
        [SerializeField, Min(0f)] private float _explosionRadius = 2.5f;

        [Header("Fan Fire")]
        [SerializeField, Range(0f, 89f)] private float _fanFireAngle = 15f;

        [Header("Heavy Ball")]
        [SerializeField, Min(1f)] private float _heavyBallDamageMultiplierPerLevel = 2f;
        [SerializeField, Range(0.01f, 1f)] private float _heavyBallSpeedMultiplierPerLevel = 0.5f;
        [SerializeField, Min(0f)] private float _heavyBallRadiusPerLevel = 2;
        [SerializeField, Min(1f)] private float _maxHeavyBallRadiusMultiplier = 5f;

        [Header("Ricochet Combo")]
        [SerializeField, Min(1)] private int _ricochetComboDamagePerLevel = 1;
        [SerializeField, Min(1)] private int _maxRicochetComboSteps = 5;

        private readonly List<Ball> _volleyBalls = new();

        private RunModifiers _runModifiers;
        private bool _isDualWieldEnabled;
        private bool _useSecondaryNext;
        private bool _isRainbowVisualEnabled;
        private bool _isValid;

        public event Action<int> Fired;

        private BallStats CurrentStats
        {
            get
            {
                BallStats stats = _ballStats;

                stats.Behavior = BallBehavior.Normal;
                stats.ExplosionRadius = 0f;
                stats.ExplosionDamage = 0;
                stats.PiercingCount = 0;

                stats.RadiusMultiplier = 1f;
                stats.RicochetComboLevel = 0;
                stats.RicochetComboDamagePerLevel = _ricochetComboDamagePerLevel;
                stats.MaxRicochetComboSteps = _maxRicochetComboSteps;

                if (_runModifiers == null)
                {
                    return stats;
                }

                int heavyBallLevel = _runModifiers.HeavyBallLevel;

                int regularDamage = stats.Damage + _runModifiers.BallDamageBonus;

                double heavyDamage = regularDamage * Math.Pow(_heavyBallDamageMultiplierPerLevel, heavyBallLevel);

                stats.Damage = heavyDamage >= int.MaxValue
                    ? int.MaxValue
                    : (int)Math.Round(
                        heavyDamage,
                        MidpointRounding.AwayFromZero);

                float heavySpeedMultiplier = Mathf.Pow(_heavyBallSpeedMultiplierPerLevel, heavyBallLevel);

                stats.Speed *= _runModifiers.BallSpeedMultiplier * heavySpeedMultiplier;

                stats.MaxBounces += _runModifiers.BounceCountBonus;
                stats.Behavior = _runModifiers.ActiveBallBehavior;
                stats.PiercingCount = _runModifiers.PiercingLevel;

                stats.RadiusMultiplier = Mathf.Min(
                    _maxHeavyBallRadiusMultiplier,
                    1f + heavyBallLevel * _heavyBallRadiusPerLevel);

                stats.RicochetComboLevel = _runModifiers.RicochetComboLevel;

                bool isExplosive = (stats.Behavior & BallBehavior.Explosive) != 0;

                if (isExplosive)
                {
                    stats.ExplosionRadius = _explosionRadius;
                    stats.ExplosionDamage = stats.Damage;
                }

                return stats;
            }
        }

        private void Awake()
        {
            if (_ballQueue == null || _playerAimer == null)
            {
                Debug.LogError("BallLauncher: BallQueue and PlayerAimer must be assigned.", this);

                enabled = false;
                return;
            }

            _isValid = true;
        }

        public void SetRunModifiers(RunModifiers modifiers)
        {
            if (_isValid == false)
            {
                return;
            }

            _runModifiers = modifiers;
            _ballQueue.SetRunModifiers(modifiers);
        }

        public void SetDualWieldEnabled(bool isEnabled)
        {
            if (_isValid == false)
            {
                return;
            }

            _isDualWieldEnabled = isEnabled;
            _useSecondaryNext = false;

            _ballQueue.SetCapacityMultiplier(
                isEnabled
                    ? DualWieldCapacityMultiplier
                    : SingleWieldCapacityMultiplier);
        }

        public void SetRainbowVisualEnabled(bool isEnabled)
        {
            _isRainbowVisualEnabled = isEnabled;
        }

        public Vector3 GetLaunchVelocity(out BallStats stats)
        {
            stats = CurrentStats;

            if (_isValid == false)
            {
                return Vector3.zero;
            }

            return _playerAimer.Direction * stats.Speed;
        }

        public bool TryLaunch()
        {
            if (_isValid == false)
            {
                return false;
            }

            bool canUseSecondary = _isDualWieldEnabled && _playerAimer.HasSecondaryFirePoint;

            bool useSecondary = canUseSecondary && _useSecondaryNext;

            Vector3 firePosition =
                useSecondary ?
                _playerAimer.SecondaryFirePointPosition :
                _playerAimer.FirePointPosition;

            Vector3 velocity = GetLaunchVelocity(out BallStats stats);

            int projectileCount = _runModifiers != null
                ? _runModifiers.FanFireProjectileCount
                : 1;

            bool hasFired = TryLaunchVolley(
                firePosition,
                velocity,
                stats,
                projectileCount);

            if (hasFired == false)
            {
                return false;
            }

            if (canUseSecondary)
            {
                _useSecondaryNext = !_useSecondaryNext;
            }

            int revolverIndex =
                useSecondary
                    ? SecondaryRevolverIndex
                    : PrimaryRevolverIndex;

            Fired?.Invoke(revolverIndex);

            return true;
        }

        public void ResetRun()
        {
            if (_isValid == false)
            {
                return;
            }

            _runModifiers = null;
            _isRainbowVisualEnabled = false;

            SetDualWieldEnabled(false);

            _ballQueue.Reset();
        }

        private bool TryLaunchVolley(
            Vector3 position,
            Vector3 velocity,
            BallStats stats,
            int projectileCount)
        {
            if (projectileCount <= 0 ||
                _ballQueue.AvailableCount < projectileCount)
            {
                return false;
            }

            _volleyBalls.Clear();

            for (int i = 0; i < projectileCount; i++)
            {
                if (_ballQueue.TryGetBall(out Ball ball))
                {
                    _volleyBalls.Add(ball);
                    continue;
                }

                ReleaseVolley();
                return false;
            }

            bool hasFired = true;

            for (int i = 0; i < _volleyBalls.Count; i++)
            {
                Ball ball = _volleyBalls[i];

                float angle = GetProjectileAngle(
                    i,
                    projectileCount);

                Vector3 projectileVelocity =
                    Quaternion.AngleAxis(
                        angle,
                        Vector3.up) * velocity;

                PrepareBall(ball);

                if (ball.Launch(
                        position,
                        projectileVelocity,
                        stats) == false)
                {
                    hasFired = false;
                }
            }

            if (hasFired == false)
            {
                ReleaseVolley();
                return false;
            }

            _volleyBalls.Clear();
            return true;
        }

        private float GetProjectileAngle(
            int projectileIndex,
            int projectileCount)
        {
            if (projectileCount <= 1)
            {
                return 0f;
            }

            float centeredIndex =
                projectileIndex -
                (projectileCount - 1) * 0.5f;

            return centeredIndex * _fanFireAngle;
        }

        private void PrepareBall(Ball ball)
        {
            ball.SetRainbowVisual(
                _isRainbowVisualEnabled);
        }

        private void ReleaseVolley()
        {
            foreach (Ball ball in _volleyBalls)
            {
                if (ball != null)
                {
                    _ballQueue.ReleaseBall(ball);
                }
            }

            _volleyBalls.Clear();
        }
    }
}