using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Level.Generation;
using WestRicochet.Gameplay.Level.Sections;
using WestRicochet.Gameplay.Obstacles.Calculations;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Gameplay.Run;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    public class ObstaclePlacer : MonoBehaviour
    {
        private const int MovementPhaseSalt = 3001;

        [Header("References")]
        [SerializeField] private ObstacleFactory _obstacleFactory;
        [SerializeField] private FinalBonusObstaclePlacer _finalBonusObstaclePlacer;
        [SerializeField] private DifficultyTiersSettings _difficultyTiersSettings;
        [SerializeField] private BonusLevelSettings _bonusLevelSettings;
        [SerializeField] private LevelEconomySettings _levelEconomySettings;
        [SerializeField] private IncomeCalculator _incomeCalculator;

        [Header("Placement")]
        [SerializeField, Min(1)] private int _maxPlacementAttempts = 200;

        private readonly List<Obstacle> _regularObstacles = new();
        private readonly List<Vector2Int> _availableAnchors = new();

        public IReadOnlyList<Obstacle> RegularObstacles => _regularObstacles;

        public int PlaceObstacles(
            Transform sectionRoot,
            int level,
            TrackSectionType sectionType,
            int levelSeed,
            int sectionIndex,
            float playerPower = 1f)
        {
            if (sectionRoot == null || _obstacleFactory == null)
            {
                Debug.LogError("ObstaclePlacer references are missing.", this);

                return 0;
            }

            if (TryMapSection(sectionType, out ObstacleSection obstacleSection) == false)
            {
                return 0;
            }

            ObstacleGrid grid = sectionRoot.GetComponent<ObstacleGrid>();

            if (grid == null)
            {
                Debug.LogWarning($"No ObstacleGrid found on section {sectionRoot.name}.", sectionRoot);

                return 0;
            }

            grid.EnsureInitialized();

            if (grid.HasCustomPlacements == false)
            {
                return 0;
            }

            int randomCellCount = grid.RandomCellCount;

            if (randomCellCount > 0 &&
                ValidateRandomSettings() == false)
            {
                return 0;
            }

            if (grid.TryBuildCustomPlacementGrid(
                out ObstaclePlacementGrid placementGrid,
                out string error) == false)
            {
                Debug.LogError(error, grid);
                return 0;
            }

            System.Random movementRandom = new(SectionSeedUtility.Create(levelSeed, sectionIndex, MovementPhaseSalt));

            int placedCount = PlaceFixedObstacles(
                grid,
                sectionRoot,
                level,
                obstacleSection,
                playerPower,
                movementRandom);

            if (randomCellCount == 0)
            {
                return placedCount;
            }

            List<ObstacleEntry> entries = GetAvailableEntries(
               level,
               obstacleSection,
               grid.Size);

            if (entries.Count == 0)
            {
                Debug.LogWarning(
                    $"No available obstacles for random cells " +
                    $"in '{grid.name}'.",
                    grid);

                return placedCount;
            }

            int targetCells = GetTargetCellCount(
                randomCellCount,
                sectionType,
                level);

            if (targetCells == 0)
            {
                return placedCount;
            }

            System.Random random = new(SectionSeedUtility.Create(levelSeed, sectionIndex));

            int occupiedCells = 0;

            for (int attempt = 0;
                 attempt < _maxPlacementAttempts && occupiedCells < targetCells;
                 attempt++)
            {
                Obstacle prefab = GetRandomEntry(entries, random).Prefab;

                Vector2Int size = ObstacleFootprintUtility.GetReservedSize(prefab);
                int footprintCells = size.x * size.y;

                if (footprintCells > targetCells - occupiedCells)
                {
                    continue;
                }

                if (TryFindAvailableRandomAnchor(grid, placementGrid, size, random, out Vector2Int anchor) == false)
                {
                    continue;
                }

                Obstacle obstacle = PlaceObstacle(prefab, anchor, grid, sectionRoot, level, obstacleSection, playerPower);

                if (obstacle == null)
                {
                    continue;
                }

                StartMovement(obstacle, prefab, grid, movementRandom);
                placementGrid.TryOccupy(anchor, size);
                occupiedCells += footprintCells;
                placedCount++;
            }

            if (occupiedCells < targetCells)
            {
                Debug.LogWarning(
                    $"Obstacle placement incomplete in " +
                    $"'{sectionRoot.name}'. " +
                    $"Target: {targetCells} of " +
                    $"{randomCellCount} cells, " +
                    $"filled: {occupiedCells}, " +
                    $"attempts: {_maxPlacementAttempts}.",
                    sectionRoot);
            }

            return placedCount;
        }

        private int PlaceFixedObstacles(
            ObstacleGrid grid,
            Transform sectionRoot,
            int level,
            ObstacleSection section,
            float playerPower,
            System.Random movementRandom)
        {
            int placedCount = 0;

            foreach (ObstacleGridFixedPlacement placement in grid.FixedPlacements)
            {
                Obstacle obstacle = PlaceObstacle(
                    placement.Prefab, placement.Anchor, grid,
                    sectionRoot, level, section, playerPower);

                if (obstacle == null)
                {
                    continue;
                }

                StartMovement(obstacle, placement.Prefab, grid, movementRandom);
                placedCount++;
            }

            return placedCount;
        }

        private Obstacle PlaceObstacle(
             Obstacle prefab,
             Vector2Int anchor,
             ObstacleGrid grid,
             Transform sectionRoot,
             int level,
             ObstacleSection section,
             float playerPower)
        {
            Obstacle obstacle = _obstacleFactory.Create(
                prefab,
                level,
                section,
                grid.GetWorldCenter(anchor, prefab.GridSize),
                grid.transform.rotation,
                sectionRoot,
                1f,
                playerPower);

            if (obstacle == null)
            {
                return null;
            }

            _regularObstacles.Add(obstacle);
            return obstacle;
        }

        private static void StartMovement(
            Obstacle obstacle,
            Obstacle prefab,
            ObstacleGrid grid,
            System.Random movementRandom)
        {
            if (obstacle.TryGetComponent(out ObstacleMovement movement) == false)
            {
                return;
            }

            Vector2Int travelCells = movement.GetTravelCells(prefab.GridSize);

            if (travelCells.x <= 0 && travelCells.y <= 0)
            {
                return;
            }

            float phase = movement.RandomizePhase
                ? (float)movementRandom.NextDouble()
                : movement.StartPhase;

            movement.Play(travelCells, grid.CellSize, phase);
        }

        private int GetTargetCellCount(
            int cellCount,
            TrackSectionType sectionType,
            int level)
        {
            if (_bonusLevelSettings.ShouldFillAllCells(level))
            {
                return cellCount;
            }

            float density = Mathf.Clamp01(
                _difficultyTiersSettings.GetSpawnDensity(
                    sectionType,
                    level));

            return Mathf.CeilToInt(cellCount * density);
        }

        private bool ValidateRandomSettings()
        {
            if (_difficultyTiersSettings != null && _bonusLevelSettings != null)
            {
                return true;
            }

            Debug.LogError("ObstaclePlacer random placement references " + "are missing.", this);

            return false;
        }

        private bool TryFindAvailableRandomAnchor(
            ObstacleGrid grid,
            ObstaclePlacementGrid placementGrid,
            Vector2Int size,
            System.Random random,
            out Vector2Int anchor)
        {
            _availableAnchors.Clear();

            for (int z = 0; z < grid.Size.y; z++)
            {
                for (int x = 0; x < grid.Size.x; x++)
                {
                    Vector2Int candidate = new(x, z);

                    if (placementGrid.CanPlace(
                            candidate,
                            size) &&
                        grid.IsRandomFootprint(
                            candidate,
                            size))
                    {
                        _availableAnchors.Add(candidate);
                    }
                }
            }

            if (_availableAnchors.Count == 0)
            {
                anchor = default;
                return false;
            }

            anchor = _availableAnchors[random.Next(_availableAnchors.Count)];

            return true;
        }

        public bool DistributeRewards(int level, float incomeMultiplier)
        {
            if (_levelEconomySettings == null ||
                _incomeCalculator == null ||
                _finalBonusObstaclePlacer == null)
            {
                Debug.LogError(
                    "Obstacle reward settings are missing.",
                    this);

                return false;
            }

            _incomeCalculator.Distribute(
                _regularObstacles,
                _levelEconomySettings.GetRegularObstacleBudget(level),
                incomeMultiplier);

            _incomeCalculator.Distribute(
                _finalBonusObstaclePlacer.PlacedObstacles,
                _levelEconomySettings.GetFinalBonusBudget(level),
                incomeMultiplier);

            return true;
        }

        public void BeginRun()
        {
            _regularObstacles.Clear();

            if (_finalBonusObstaclePlacer != null)
            {
                _finalBonusObstaclePlacer.Clear();
            }
        }

        public void ReleaseObstacles()
        {
            _regularObstacles.Clear();

            if (_finalBonusObstaclePlacer != null)
            {
                _finalBonusObstaclePlacer.Clear();
            }

            if (_obstacleFactory != null)
            {
                _obstacleFactory.ReleaseAll();
            }
        }

        private List<ObstacleEntry> GetAvailableEntries(int level, ObstacleSection section, Vector2Int gridSize)
        {
            List<ObstacleEntry> result = new();

            foreach (ObstacleEntry entry in _obstacleFactory.Entries)
            {
                if (entry == null ||
                    entry.Prefab == null ||
                    entry.Weight <= 0 ||
                    entry.IsAvailable(level, section) == false)
                {
                    continue;
                }

                Vector2Int size = ObstacleFootprintUtility.GetReservedSize(entry.Prefab);

                if (size.x < 1 || size.y < 1 || size.x > gridSize.x || size.y > gridSize.y)
                {
                    continue;
                }

                result.Add(entry);
            }

            return result;
        }

        private bool TryMapSection(TrackSectionType type, out ObstacleSection section)
        {
            switch (type)
            {
                case TrackSectionType.Safe:
                    section = ObstacleSection.Safe;
                    return true;

                case TrackSectionType.Challenge:
                    section = ObstacleSection.Challenge;
                    return true;

                default:
                    section = default;
                    return false;
            }
        }

        private static ObstacleEntry GetRandomEntry(List<ObstacleEntry> entries, System.Random random)
        {
            int totalWeight = 0;

            foreach (ObstacleEntry entry in entries)
            {
                totalWeight += entry.Weight;
            }

            int roll = random.Next(totalWeight);

            foreach (ObstacleEntry entry in entries)
            {
                roll -= entry.Weight;

                if (roll < 0)
                {
                    return entry;
                }
            }

            return entries[entries.Count - 1];
        }
    }
}