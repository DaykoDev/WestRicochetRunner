using System;
using UnityEngine;
using WestRicochet.Gameplay.Run;

namespace WestRicochet.Gameplay.Balls
{
    [Serializable]
    public sealed class BallStatsCalculator
    {
        [Header("Explosive Balls")]
        [SerializeField, Min(0f)] private float _explosionRadius = 2.5f;

        [Header("Heavy Ball")]
        [SerializeField, Min(1f)] private float _heavyBallDamageMultiplierPerLevel = 2f;
        [SerializeField, Range(0.01f, 1f)] private float _heavyBallSpeedMultiplierPerLevel = 0.5f;
        [SerializeField, Min(0f)] private float _heavyBallRadiusPerLevel = 1f;
        [SerializeField, Min(1f)] private float _maxHeavyBallRadiusMultiplier = 5f;

        [Header("Ricochet Combo")]
        [SerializeField, Min(1)] private int _ricochetComboDamagePerLevel = 1;
        [SerializeField, Min(1)] private int _maxRicochetComboSteps = 5;

        public BallStats Calculate(BallStats baseStats, RunModifiers modifiers)
        {
            BallStats stats = baseStats;

            ResetRuntimeStats(ref stats);

            if (modifiers == null)
            {
                return stats;
            }

            int heavyBallLevel = modifiers.HeavyBallLevel;

            double regularDamage = (double)stats.Damage + modifiers.BallDamageBonus;

            double heavyDamage =
                regularDamage * Math.Pow(
                    _heavyBallDamageMultiplierPerLevel,
                    heavyBallLevel);

            stats.Damage = heavyDamage >= int.MaxValue
                ? int.MaxValue
                : (int)Math.Round(
                    heavyDamage,
                    MidpointRounding.AwayFromZero);

            float heavySpeedMultiplier = Mathf.Pow(
                _heavyBallSpeedMultiplierPerLevel,
                heavyBallLevel);

            stats.Speed *=
                modifiers.BallSpeedMultiplier
                * heavySpeedMultiplier;

            stats.MaxBounces += modifiers.BounceCountBonus;
            stats.Behavior = modifiers.ActiveBallBehavior;
            stats.PiercingCount = modifiers.PiercingLevel;

            stats.RadiusMultiplier = Mathf.Min(
                _maxHeavyBallRadiusMultiplier,
                1f + heavyBallLevel * _heavyBallRadiusPerLevel);

            stats.RicochetComboLevel = modifiers.RicochetComboLevel;

            bool isExplosive =
                (stats.Behavior & BallBehavior.Explosive) != 0;

            if (isExplosive)
            {
                stats.ExplosionRadius = _explosionRadius;
                stats.ExplosionDamage = stats.Damage;
            }

            return stats;
        }

        private void ResetRuntimeStats(ref BallStats stats)
        {
            stats.Behavior = BallBehavior.Normal;
            stats.ExplosionRadius = 0f;
            stats.ExplosionDamage = 0;
            stats.PiercingCount = 0;

            stats.RadiusMultiplier = 1f;
            stats.RicochetComboLevel = 0;
            stats.RicochetComboDamagePerLevel = _ricochetComboDamagePerLevel;
            stats.MaxRicochetComboSteps = _maxRicochetComboSteps;
        }
    }
}