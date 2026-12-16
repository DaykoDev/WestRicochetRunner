using System;
using UnityEngine;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    [Serializable]
    public sealed class ObstacleGridFixedPlacement
    {
        [SerializeField] private Obstacle _prefab;
        [SerializeField] private Vector2Int _anchor;
        
        public ObstacleGridFixedPlacement(
            Obstacle prefab,
            Vector2Int anchor)
        {
            _prefab = prefab;
            _anchor = anchor;
        }

        public Obstacle Prefab => _prefab;
        public Vector2Int Anchor => _anchor;
        public Vector2Int ReservedSize => ObstacleFootprintUtility.GetReservedSize(_prefab);
        public Vector2Int TravelCells => _prefab == null
            ? Vector2Int.zero
            : ReservedSize - _prefab.GridSize;

        public bool ContainsCell(Vector2Int cell)
        {
            if (_prefab == null)
            {
                return false;
            }

            Vector2Int size = ReservedSize;

            return cell.x >= _anchor.x &&
                cell.y >= _anchor.y &&
                cell.x < _anchor.x + size.x &&
                cell.y < _anchor.y + size.y;
        }
    }
}