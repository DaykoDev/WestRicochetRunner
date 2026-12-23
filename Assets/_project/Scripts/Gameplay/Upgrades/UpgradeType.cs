namespace WestRicochet.Gameplay.Upgrades
{
    public enum UpgradeType
    {
        BallCount,
        FireRate,
        BallSpeed,
        BounceCount,
        ExplosiveBalls,
        PiercingBalls,
        FanFire,
        HeavyBalls,
        RicochetCombo
    }

    public static class UpgradeTypeExtensions
    {
        public static bool IsSpecial(this UpgradeType type)
        {
            return type == UpgradeType.ExplosiveBalls ||
                   type == UpgradeType.PiercingBalls ||
                   type == UpgradeType.FanFire ||
                   type == UpgradeType.HeavyBalls ||
                   type == UpgradeType.RicochetCombo;
        }
    }
}