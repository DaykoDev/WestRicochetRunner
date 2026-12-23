using System;
using WestRicochet.Gameplay.Balls;
using WestRicochet.Gameplay.Upgrades;

namespace WestRicochet.Gameplay.Run
{
    public class RunModifiers
    {
        private const float PercentageToFraction = 100f;

        private const float BaseBallDamage = 1f;
        private const float BaseBouncePower = 1f;
        private const int FreeBallCountUpgrades = 1;

        private const float CapacityHealthPerExtraUpgrade = 0.2f;
        private const float FireRateHealthExponent = 0.25f;
        private const float BounceHealthExponent = 0.2f;
        private const float DamageHealthExponent = 0.5f;
        private const float MaxSecondaryHealthMultiplier = 1.25f;

        private const float BouncePowerPerLevel = 0.5f;

        private const int BallsPerFanFireLevel = 3;
        public event Action Changed;

        public int BallCountBonus { get; private set; }
        public int BounceCountBonus { get; private set; }

        public float FireRateBonus { get; private set; }
        public float BallSpeedBonus { get; private set; }
        public int BallDamageBonus { get; private set; }

        public float FireRateMultiplier => 1f + FireRateBonus;
        public float BallSpeedMultiplier => 1f + BallSpeedBonus;
        public float IncomeMultiplier { get; private set; } = 1f;

        public BallBehavior ActiveBallBehavior { get; private set; } = BallBehavior.Normal;

        public int FanFireLevel { get; private set; }
        public int PiercingLevel { get; private set; }
        public int HeavyBallLevel { get; private set; }
        public int RicochetComboLevel { get; private set; }

        public bool IsFanFireEnabled => FanFireLevel > 0;

        public int FanFireProjectileCount =>
            Math.Max(
                1,
                FanFireLevel * BallsPerFanFireLevel);

        public float GetObstacleHealthMultiplier()
        {
            float damageRatio = (BaseBallDamage + BallDamageBonus) / BaseBallDamage;

            float damageHealthMultiplier = MathF.Pow(damageRatio, DamageHealthExponent);

            int scaledBallUpgrades = Math.Max(
                0,
                BallCountBonus - FreeBallCountUpgrades);

            float capacityPower =
                1f +
                scaledBallUpgrades *
                CapacityHealthPerExtraUpgrade;

            float fireRatePower = MathF.Pow(
                FireRateMultiplier,
                FireRateHealthExponent);

            float bouncePower = MathF.Pow(
                BaseBouncePower +
                BounceCountBonus * BouncePowerPerLevel,
                BounceHealthExponent);

            float secondaryMultiplier =
                capacityPower *
                fireRatePower *
                bouncePower;

            float secondaryHealthMultiplier = MathF.Min(
                MaxSecondaryHealthMultiplier,
                secondaryMultiplier);

            float multiplier =
                damageHealthMultiplier *
                secondaryHealthMultiplier;

            return MathF.Max(1f, multiplier);
        }

        public void Apply(UpgradeType type, float value)
        {
            if (TryApplySpecial(type))
            {
                return;
            }

            if (IsValidPositive(value) == false)
            {
                return;
            }

            switch (type)
            {
                case UpgradeType.BallCount:
                    BallCountBonus = AddBonus(BallCountBonus, value);
                    break;

                case UpgradeType.FireRate:
                    FireRateBonus = AddPositive(FireRateBonus, ConvertPercentageToFraction(value));
                    break;

                case UpgradeType.BallSpeed:
                    BallSpeedBonus = AddPositive(BallSpeedBonus, ConvertPercentageToFraction(value));
                    break;

                case UpgradeType.BounceCount:
                    BounceCountBonus = AddBonus(BounceCountBonus, value);
                    break;

                default:
                    return;
            }

            Changed?.Invoke();
        }

        public void AddBallDamageBonus(int value)
        {
            if (value <= 0)
            {
                return;
            }

            BallDamageBonus = AddBonus(BallDamageBonus, value);
            Changed?.Invoke();
        }

        public void AddIncomeMultiplierBonus(float value)
        {
            if (IsValidPositive(value) == false)
            {
                return;
            }

            IncomeMultiplier = AddPositive(IncomeMultiplier, value);
            Changed?.Invoke();
        }

        private bool TryApplySpecial(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.ExplosiveBalls:
                    ActiveBallBehavior |= BallBehavior.Explosive;

                    break;

                case UpgradeType.PiercingBalls:
                    ActiveBallBehavior |= BallBehavior.Piercing;

                    if (PiercingLevel < int.MaxValue)
                    {
                        PiercingLevel++;
                    }

                    break;

                case UpgradeType.FanFire:
                    if (FanFireLevel < int.MaxValue)
                    {
                        FanFireLevel++;
                    }

                    break;

                case UpgradeType.HeavyBalls:
                    if (HeavyBallLevel < int.MaxValue)
                    {
                        HeavyBallLevel++;
                    }

                    break;

                case UpgradeType.RicochetCombo:
                    if (RicochetComboLevel < int.MaxValue)
                    {
                        RicochetComboLevel++;
                    }

                    break;

                default:
                    return false;
            }

            Changed?.Invoke();
            return true;
        }

        private static bool IsValidPositive(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float AddPositive(float current, float value)
        {
            double result = (double)current + value;

            return result >= float.MaxValue ? float.MaxValue : (float)result;
        }

        private static int AddBonus(int current, float value)
        {
            double increase = Math.Round(value, MidpointRounding.AwayFromZero);

            if (increase <= 0d)
            {
                return current;
            }

            if (increase >= int.MaxValue - (double)current)
            {
                return int.MaxValue;
            }

            return current + (int)increase;
        }

        private static float ConvertPercentageToFraction(float value)
        {
            return value / PercentageToFraction;
        }
    }
}