using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    [DisallowMultipleComponent]
    public sealed class ObstacleGrid : MonoBehaviour
    {
        private static readonly Color SpawnCellColor = new(0.2f, 0.9f, 0.2f, 0.35f);
        private static readonly Color EmptyCellColor = new(0.9f, 0.2f, 0.2f, 0.25f);
        private static readonly Color LineColor = new(1f, 1f, 1f, 0.5f);
        private static readonly Color MovingCellColor = new(0.95f, 0.55f, 0.15f, 0.4f);

        private const float MinimumCellSize = 0.5f;
        private const float CellVisualScale = 0.96f;
        private const float CellVisualHeight = 0.02f;
        private const float CellVisualCenterOffset = 0.02f;
        private const float LineVisualOffset = 0.03f;

        [Header("Floor")]
        [SerializeField] private MeshFilter _floor;
        [SerializeField] private Vector3 _localOffset;

        [Header("Grid")]
        [SerializeField, Min(MinimumCellSize)] private float _cellSize = 1f;

        [Header("Painting")]
        [SerializeField] private ObstacleCatalog _catalog;

        [SerializeField, HideInInspector] private bool[] _randomCells;
        [SerializeField, HideInInspector] private List<ObstacleGridFixedPlacement> _fixedPlacements = new();
        [SerializeField, HideInInspector] private Vector2Int _size;

        private Vector3 _gridStart;

        public Vector2Int Size => _size;
        public ObstacleCatalog Catalog => _catalog;
        public IReadOnlyList<ObstacleGridFixedPlacement> FixedPlacements => _fixedPlacements;

        public int RandomCellCount => CountCells(_randomCells);
        public bool HasCustomPlacements => _fixedPlacements?.Count > 0 || RandomCellCount > 0;
        public float CellSize => _cellSize;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnValidate()
        {
            EnsureInitialized();
        }

        private void OnDrawGizmosSelected()
        {
            if (IsFloorAvailable() == false)
            {
                return;
            }

            EnsureInitialized();

            if (HasValidSize(_size) == false)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            DrawCells();
            DrawLines();

            Gizmos.matrix = previousMatrix;
        }

        public void EnsureInitialized()
        {
            _cellSize = Mathf.Max(MinimumCellSize, _cellSize);

            if (TryGetFloorBounds(out Bounds bounds) == false)
            {
                _size = Vector2Int.zero;
                _gridStart = Vector3.zero;
                return;
            }

            Vector2Int newSize = new(
                Mathf.Max(0, Mathf.FloorToInt(bounds.size.x / _cellSize)),
                Mathf.Max(0, Mathf.FloorToInt(bounds.size.z / _cellSize)));

            _gridStart = new Vector3(
                bounds.center.x - newSize.x * _cellSize * 0.5f,
                bounds.max.y,
                bounds.center.z - newSize.y * _cellSize * 0.5f) + _localOffset;

            int requiredLength = newSize.x * newSize.y;

            if (_size == newSize && HasValidCells(_randomCells))
            {
                return;
            }

            bool[] previousRandomCells = _randomCells;
            Vector2Int previousSize = _size;

            bool hasPreviousGrid = HasValidCells(previousRandomCells, previousSize);

            _size = newSize;
            _randomCells = new bool[requiredLength];

            if (hasPreviousGrid)
            {
                CopyPreviousCells(
                    previousRandomCells,
                    previousSize,
                    _randomCells);
            }
        }

        public bool IsRandomCell(Vector2Int cell)
        {
            return IsInside(cell) &&
                HasValidCells(_randomCells) &&
                _randomCells[GetCellIndex(cell)];
        }

        public bool IsRandomFootprint(Vector2Int anchor, Vector2Int size)
        {
            return CanUseFootprint(anchor, size, true);
        }

        public bool SetRandomCell(Vector2Int cell, out string error)
        {
            if (IsInside(cell) == false)
            {
                error = $"Cell {cell} is outside the grid.";
                return false;
            }

            RemoveFixedAt(cell);
            _randomCells[GetCellIndex(cell)] = true;

            error = null;
            return true;
        }

        public bool SetFixedObstacle(Obstacle prefab, Vector2Int anchor, out string error)
        {
            if (prefab == null)
            {
                error = "Obstacle prefab is not assigned.";
                return false;
            }

            Vector2Int size = ObstacleFootprintUtility.GetReservedSize(prefab);

            if (CanUseFootprint(anchor, size) == false)
            {
                error =
                    $"Cannot place '{prefab.name}' at {anchor}. " +
                    "Its footprint is outside the grid.";

                return false;
            }

            for (int z = 0; z < size.y; z++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    ClearCell(new Vector2Int(
                        anchor.x + x,
                        anchor.y + z));
                }
            }

            _fixedPlacements.Add(new ObstacleGridFixedPlacement(prefab, anchor));

            error = null;
            return true;
        }

        public void ClearCell(Vector2Int cell)
        {
            if (IsInside(cell) == false)
            {
                return;
            }

            RemoveFixedAt(cell);

            if (HasValidCells(_randomCells))
            {
                _randomCells[GetCellIndex(cell)] = false;
            }
        }

        public void ClearPlacements()
        {
            _fixedPlacements?.Clear();

            if (_randomCells != null)
            {
                Array.Clear(_randomCells, 0, _randomCells.Length);
            }
        }

        public ObstacleGridFixedPlacement GetFixedPlacementAt(Vector2Int cell)
        {
            if (_fixedPlacements == null)
            {
                return null;
            }

            foreach (ObstacleGridFixedPlacement placement in _fixedPlacements)
            {
                if (placement != null && placement.ContainsCell(cell))
                {
                    return placement;
                }
            }

            return null;
        }

        public bool TryBuildCustomPlacementGrid(out ObstaclePlacementGrid placementGrid, out string error)
        {
            placementGrid = null;

            if (HasValidSize(_size) == false)
            {
                error = $"ObstacleGrid '{name}' is not initialized.";
                return false;
            }

            placementGrid = new ObstaclePlacementGrid(this);

            if (_fixedPlacements != null)
            {
                foreach (ObstacleGridFixedPlacement placement in _fixedPlacements)
                {
                    if (placement == null || placement.Prefab == null)
                    {
                        error = $"ObstacleGrid '{name}' contains an empty fixed placement.";
                        return false;
                    }

                    if (placementGrid.TryOccupy(placement.Anchor, placement.ReservedSize) == false)
                    {
                        error =
                            $"Invalid fixed placement of '{placement.Prefab.name}' " +
                            $"at {placement.Anchor} in '{name}'.";

                        return false;
                    }
                }
            }

            for (int z = 0; z < _size.y; z++)
            {
                for (int x = 0; x < _size.x; x++)
                {
                    Vector2Int cell = new(x, z);

                    if (IsRandomCell(cell) && placementGrid.CanPlace(cell,Vector2Int.one) == false)
                    {
                        error =
                            $"Random cell {cell} in '{name}' " +
                            "is covered by a fixed obstacle.";

                        return false;
                    }
                }
            }

            error = null;
            return true;
        }

        public Vector3 GetWorldCenter(Vector2Int anchor, Vector2Int footprintSize)
        {
            if (IsFloorAvailable() == false)
            {
                throw new InvalidOperationException(
                    $"{name}: No floor assigned with a MeshFilter and Mesh.");
            }

            Vector3 localCenter = GetLocalCenter(anchor, footprintSize);
            return transform.TransformPoint(localCenter);
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 &&
                cell.y >= 0 &&
                cell.x < _size.x &&
                cell.y < _size.y;
        }

        private bool CanUseFootprint(Vector2Int anchor, Vector2Int size, bool randomOnly = false)
        {
            if (size.x < 1 || size.y < 1)
            {
                return false;
            }

            for (int z = 0; z < size.y; z++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    Vector2Int cell = new(
                        anchor.x + x,
                        anchor.y + z);

                    bool isValid = randomOnly ? IsRandomCell(cell) : IsInside(cell);

                    if (isValid == false)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void RemoveFixedAt(Vector2Int cell)
        {
            _fixedPlacements?.RemoveAll(
                placement =>
                    placement != null &&
                    placement.ContainsCell(cell));
        }

        private int CountCells(bool[] cells)
        {
            if (HasValidCells(cells) == false)
            {
                return 0;
            }

            int count = 0;

            foreach (bool cell in cells)
            {
                if (cell)
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasValidCells(bool[] cells)
        {
            return HasValidCells(cells, _size);
        }

        private static bool HasValidCells(bool[] cells, Vector2Int size)
        {
            return HasValidSize(size) && cells != null && cells.Length == size.x * size.y;
        }

        private static bool HasValidSize(Vector2Int size)
        {
            return size.x > 0 && size.y > 0;
        }

        private bool IsFloorAvailable()
        {
            return _floor != null && _floor.sharedMesh != null;
        }

        private bool TryGetFloorBounds(out Bounds bounds)
        {
            bounds = default;

            if (IsFloorAvailable() == false)
            {
                return false;
            }

            Bounds meshBounds = _floor.sharedMesh.bounds;

            Matrix4x4 floorToGrid =
                transform.worldToLocalMatrix *
                _floor.transform.localToWorldMatrix;

            Vector3 meshMin = meshBounds.min;
            Vector3 meshMax = meshBounds.max;

            Vector3 gridMin = Vector3.positiveInfinity;
            Vector3 gridMax = Vector3.negativeInfinity;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new(
                            x == 0 ? meshMin.x : meshMax.x,
                            y == 0 ? meshMin.y : meshMax.y,
                            z == 0 ? meshMin.z : meshMax.z);

                        Vector3 gridCorner = floorToGrid.MultiplyPoint3x4(corner);

                        gridMin = Vector3.Min(gridMin, gridCorner);
                        gridMax = Vector3.Max(gridMax, gridCorner);
                    }
                }
            }

            bounds = new Bounds();
            bounds.SetMinMax(gridMin, gridMax);
            return true;
        }

        private Vector3 GetLocalCenter(Vector2Int anchor, Vector2Int footprintSize)
        {
            return _gridStart + new Vector3(
                (anchor.x + footprintSize.x * 0.5f) * _cellSize,
                0f,
                (anchor.y + footprintSize.y * 0.5f) * _cellSize);
        }

        private int GetCellIndex(Vector2Int cell)
        {
            return cell.y * _size.x + cell.x;
        }

        private void CopyPreviousCells(bool[] previousCells, Vector2Int previousSize, bool[] destination)
        {
            if (previousCells == null)
            {
                return;
            }

            int copyWidth = Mathf.Min(previousSize.x, _size.x);
            int copyLength = Mathf.Min(previousSize.y, _size.y);

            for (int z = 0; z < copyLength; z++)
            {
                for (int x = 0; x < copyWidth; x++)
                {
                    int previousIndex = z * previousSize.x + x;

                    if (previousIndex < previousCells.Length)
                    {
                        destination[z * _size.x + x] = previousCells[previousIndex];
                    }
                }
            }
        }

        private void DrawCells()
        {
            Vector3 cellScale = new(
                _cellSize * CellVisualScale,
                CellVisualHeight,
                _cellSize * CellVisualScale);

            for (int z = 0; z < _size.y; z++)
            {
                for (int x = 0; x < _size.x; x++)
                {
                    Vector2Int cell = new(x, z);

                    Gizmos.color = GetCellColor(cell);

                    Vector3 center = GetLocalCenter(cell, Vector2Int.one);
                    center.y += CellVisualCenterOffset;
                    Gizmos.DrawCube(center, cellScale);
                }
            }
        }

        private Color GetCellColor(Vector2Int cell)
        {
            ObstacleGridFixedPlacement placement = GetFixedPlacementAt(cell);

            if (placement != null)
            {
                return placement.TravelCells == Vector2Int.zero
                    ? SpawnCellColor
                    : MovingCellColor;
            }

            return IsRandomCell(cell)
                ? SpawnCellColor
                : EmptyCellColor;
        }

        private void DrawLines()
        {
            Gizmos.color = LineColor;

            Vector3 start = _gridStart + Vector3.up * LineVisualOffset;
            float width = _size.x * _cellSize;
            float length = _size.y * _cellSize;

            for (int x = 0; x <= _size.x; x++)
            {
                Vector3 lineStart = start + Vector3.right * (x * _cellSize);
                Vector3 lineEnd = lineStart + Vector3.forward * length;
                Gizmos.DrawLine(lineStart, lineEnd);
            }

            for (int z = 0; z <= _size.y; z++)
            {
                Vector3 lineStart = start + Vector3.forward * (z * _cellSize);
                Vector3 lineEnd = lineStart + Vector3.right * width;
                Gizmos.DrawLine(lineStart, lineEnd);
            }
        }
    }
}