using System.Collections.Generic;
using UnityEngine;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    [CreateAssetMenu(fileName = "ObstacleCatalog", menuName = "Game/Obstacles/Obstacle Catalog")]
    public sealed class ObstacleCatalog : ScriptableObject
    {
        [SerializeField] private ObstacleEntry[] _entries;

        public IReadOnlyList<ObstacleEntry> Entries => _entries;
    }
}