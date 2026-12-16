using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Obstacles.Spawning;

[CustomEditor(typeof(ObstacleGrid))]
public sealed class ObstacleGridEditor : Editor
{
    private enum BrushType
    {
        Empty,
        Random,
        Fixed
    }

    private const float PaletteButtonWidth = 125f;
    private const int PaletteColumns = 2;
    private const int MaximumNameLength = 8;

    private static readonly Color FixedCellColor = new(0.55f, 0.8f, 1f);

    private static readonly Color RandomCellColor = new(1f, 0.85f, 0.35f);
    private static readonly Color MovingCellColor = new(1f, 0.6f, 0.2f);

    private readonly List<ObstacleEntry> _paletteEntries = new();

    private BrushType _brushType = BrushType.Random;
    private Obstacle _selectedPrefab;

    private Vector2 _paletteScrollPosition;
    private Vector2 _paintScrollPosition;

    private string _message;
    private MessageType _messageType;

    public override void OnInspectorGUI()
    {
        ObstacleGrid grid = (ObstacleGrid)target;

        grid.EnsureInitialized();

        serializedObject.Update();

        SerializedProperty floor =
            serializedObject.FindProperty("_floor");

        EditorGUILayout.PropertyField(floor);
        DrawProperty("_localOffset");
        DrawProperty("_cellSize");

        EditorGUI.BeginDisabledGroup(true);

        EditorGUILayout.Vector2IntField(
            "Calculated Size",
            grid.Size);

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space();
        DrawProperty("_catalog");
        serializedObject.ApplyModifiedProperties();

        if (grid.Size.x <= 0 || grid.Size.y <= 0)
        {
            return;
        }

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            "Obstacle Painting",
            EditorStyles.boldLabel);

        DrawPalette(grid);
        DrawClearButton(grid);
        DrawValidation(grid);

        EditorGUILayout.LabelField(
            $"Fixed: {grid.FixedPlacements.Count}    " +
            $"Random cells: {grid.RandomCellCount}",
            EditorStyles.boldLabel);

        DrawPaintedGrid(grid);
    }

    private void DrawProperty(string propertyName)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName));
    }

    private void DrawPalette(ObstacleGrid grid)
    {
        EditorGUILayout.BeginHorizontal();
        DrawBrushButton("Empty", BrushType.Empty);
        DrawBrushButton("Random", BrushType.Random);
        EditorGUILayout.EndHorizontal();
        CollectPaletteEntries(grid);

        _paletteScrollPosition =
            EditorGUILayout.BeginScrollView(
                _paletteScrollPosition,
                GUILayout.MaxHeight(175f));

        for (int i = 0; i < _paletteEntries.Count; i++)
        {
            if (i % PaletteColumns == 0)
            {
                EditorGUILayout.BeginHorizontal();
            }

            ObstacleEntry entry = _paletteEntries[i];
            Obstacle prefab = entry.Prefab;

            GUIContent content = new(
                prefab.name,
                $"Min Level: {entry.MinLevel}\n" +
                $"Footprint: {prefab.GridSize.x} × " +
                $"{prefab.GridSize.y}");

            DrawBrushButton(
                content,
                BrushType.Fixed,
                prefab,
                28f);

            if (i % PaletteColumns == PaletteColumns - 1 ||
                i == _paletteEntries.Count - 1)
            {
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private void CollectPaletteEntries(ObstacleGrid grid)
    {
        _paletteEntries.Clear();

        if (grid.Catalog == null ||
            grid.Catalog.Entries == null)
        {
            return;
        }

        foreach (ObstacleEntry entry
                 in grid.Catalog.Entries)
        {
            if (entry != null && entry.Prefab != null)
            {
                _paletteEntries.Add(entry);
            }
        }
    }

    private void DrawBrushButton(string label, BrushType brushType)
    {
        DrawBrushButton(
            new GUIContent(label),
            brushType,
            null,
            26f);
    }

    private void DrawBrushButton(
        GUIContent content,
        BrushType brushType,
        Obstacle prefab,
        float height)
    {
        bool selected =
            _brushType == brushType &&
            (brushType != BrushType.Fixed ||
             _selectedPrefab == prefab);

        if (GUILayout.Toggle(
            selected,
            content,
            EditorStyles.miniButton,
            GUILayout.Width(PaletteButtonWidth),
            GUILayout.Height(height)))
        {
            _brushType = brushType;
            _selectedPrefab = prefab;
        }
    }

    private void DrawClearButton(ObstacleGrid grid)
    {
        if (!GUILayout.Button("Clear painted cells"))
        {
            return;
        }

        Undo.RecordObject(
            grid,
            "Clear Painted Obstacle Cells");

        grid.ClearPlacements();
        MarkChanged(grid);
        _message = null;
    }

    private void DrawValidation(ObstacleGrid grid)
    {
        if (string.IsNullOrEmpty(_message) == false)
        {
            EditorGUILayout.HelpBox(
                _message,
                _messageType);
        }

        if (grid.TryBuildCustomPlacementGrid(
            out _,
            out string error) == false)
        {
            EditorGUILayout.HelpBox(
                error,
                MessageType.Warning);
        }
    }

    private void DrawPaintedGrid(ObstacleGrid grid)
    {
        Vector2Int size = grid.Size;

        _paintScrollPosition =
            EditorGUILayout.BeginScrollView(
                _paintScrollPosition,
                GUILayout.MaxHeight(420f));

        for (int z = size.y - 1; z >= 0; z--)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(
                z.ToString(),
                GUILayout.Width(22f));

            for (int x = 0; x < size.x; x++)
            {
                DrawPaintedCell(
                    grid,
                    new Vector2Int(x, z));
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawPaintedCell(ObstacleGrid grid, Vector2Int cell)
    {
        ObstacleGridFixedPlacement placement = grid.GetFixedPlacementAt(cell);

        Color previousColor = GUI.backgroundColor;

        GUIContent content = GetCellContent(
            cell,
            placement,
            grid.IsRandomCell(cell));

        if (placement != null)
        {
            GUI.backgroundColor = placement.TravelCells == Vector2Int.zero
                ? FixedCellColor
                : MovingCellColor;
        }
        else if (grid.IsRandomCell(cell))
        {
            GUI.backgroundColor = RandomCellColor;
        }

        bool clicked = GUILayout.Button(
            content,
            GUILayout.Width(70f),
            GUILayout.Height(24f));

        GUI.backgroundColor = previousColor;

        if (clicked)
        {
            HandleCellClick(grid, cell);
        }
    }

    private static GUIContent GetCellContent(
        Vector2Int cell,
        ObstacleGridFixedPlacement placement,
        bool isRandom)
    {
        if (placement != null)
        {
            Obstacle prefab = placement.Prefab;

            Vector2Int reserved = placement.ReservedSize;

            string corridor = reserved == prefab.GridSize
                ? string.Empty
                : $"\nCorridor: {reserved.x} × {reserved.y}";

            return new GUIContent(
                GetShortName(prefab.name),
                $"{prefab.name}\nAnchor: {placement.Anchor}\n" +
                $"Size: {prefab.GridSize.x} × {prefab.GridSize.y}" +
                corridor);
        }

        return isRandom
            ? new GUIContent(
                "R",
                $"Random fill cell {cell}")
            : new GUIContent(
                ".",
                $"Empty cell {cell}");
    }

    private void HandleCellClick(
        ObstacleGrid grid,
        Vector2Int cell)
    {
        if (_brushType == BrushType.Fixed &&
            _selectedPrefab == null)
        {
            ShowMessage(
                "Сначала выбери препятствие в палитре.",
                MessageType.Info);

            return;
        }

        Undo.RecordObject(
            grid,
            "Paint Obstacle Cell");

        string error = null;
        bool changed;

        switch (_brushType)
        {
            case BrushType.Empty:
                grid.ClearCell(cell);
                changed = true;
                break;

            case BrushType.Random:
                changed = grid.SetRandomCell(
                    cell,
                    out error);
                break;

            case BrushType.Fixed:
                changed = grid.SetFixedObstacle(
                    _selectedPrefab,
                    cell,
                    out error);
                break;

            default:
                changed = false;
                break;
        }

        if (changed)
        {
            MarkChanged(grid);
            _message = null;
        }
        else
        {
            ShowMessage(
                error,
                MessageType.Warning);
        }
    }

    private void ShowMessage(
        string message,
        MessageType type)
    {
        _message = message;
        _messageType = type;
    }

    private static void MarkChanged(ObstacleGrid grid)
    {
        EditorUtility.SetDirty(grid);

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            grid);
    }

    private static string GetShortName(string prefabName)
    {
        return prefabName.Length <= MaximumNameLength
            ? prefabName
            : prefabName.Substring(
                0,
                MaximumNameLength);
    }
}