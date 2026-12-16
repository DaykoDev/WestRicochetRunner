using UnityEngine;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    public static class ObstacleFootprintUtility
    {
        public static Vector2Int GetReservedSize(Obstacle prefab)
        {
            if (prefab == null)
            {
                return Vector2Int.zero;
            }

            Vector2Int footprint = prefab.GridSize;

            return prefab.TryGetComponent(out ObstacleMovement movement)
                ? movement.GetReservedSize(footprint)
                : footprint;
        }
    }
}