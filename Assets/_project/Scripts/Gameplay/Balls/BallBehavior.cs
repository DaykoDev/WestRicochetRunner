using System;

namespace WestRicochet.Gameplay.Balls
{
    [Flags]
    public enum BallBehavior
    {
        Normal = 0,
        Explosive = 1 << 0,
        Piercing = 1 << 1
    }
}