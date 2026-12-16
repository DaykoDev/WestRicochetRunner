using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Infrastructure.Pooling;
using Random = System.Random;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public sealed class EnvironmentPropPlacer
    {
        public readonly struct SpawnedProp
        {
            public readonly Transform Transform;
            public readonly Bounds LocalBounds;

            public SpawnedProp(
                Transform transform,
                Bounds localBounds)
            {
                Transform = transform;
                LocalBounds = localBounds;
            }
        }

        private readonly Object _logContext;
        private readonly Transform _poolRoot;
        private readonly List<EnvironmentPropDefinition> _availableProps = new();
        private readonly List<PropFootprint> _placedProps = new();
        private readonly Dictionary<GameObject, ComponentPool<Transform>> _pools = new();
        private readonly List<SpawnedProp> _spawnedProps = new();

        private float _horizontalBoundsMultiplier = 1f;
        private EnvironmentBiomeDefinition _biome;
        private EnvironmentBiomeLayoutSettings _layout;
        private float _trackHalfWidth;

        private struct PropPlacementContext
        {
            public Transform EnvironmentRoot;
            public float BlockStart;
            public int SlotIndex;
            public float SlotLength;
            public float InnerOffset;
            public float OuterOffset;
            public bool FirstPropOnLeft;
            public int TotalWeight;
            public Random Random;
        }

        private readonly struct PropFootprint
        {
            public readonly float MinX;
            public readonly float MaxX;
            public readonly float MinZ;
            public readonly float MaxZ;

            public PropFootprint(Bounds bounds)
            {
                MinX = bounds.min.x;
                MaxX = bounds.max.x;
                MinZ = bounds.min.z;
                MaxZ = bounds.max.z;
            }

            public bool Intersects(PropFootprint other, float spacing)
            {
                return MinX < other.MaxX + spacing &&
                       MaxX + spacing > other.MinX &&
                       MinZ < other.MaxZ + spacing &&
                       MaxZ + spacing > other.MinZ;
            }
        }

        public EnvironmentPropPlacer(Object logContext, Transform poolParent)
        {
            _logContext = logContext;

            GameObject poolRoot = new("Environment Prop Pool");

            _poolRoot = poolRoot.transform;
            _poolRoot.SetParent(poolParent, false);

            poolRoot.SetActive(false);
        }

        public IReadOnlyList<SpawnedProp> SpawnedProps => _spawnedProps;

        public void Initialize(
            EnvironmentGenerationSettings settings,
            EnvironmentBiomeDefinition biome,
            float horizontalBoundsMultiplier = 1f)
        {
            _biome = biome;
            _layout = biome.Layout;

            _trackHalfWidth = settings.TrackWidth * 0.5f;

            _horizontalBoundsMultiplier = Mathf.Max(1f, horizontalBoundsMultiplier);
        }

        public void GenerateSideProps(
            Transform environmentRoot,
            float trackLength,
            int level,
            Random random)
        {
            ReleaseProps();
            _placedProps.Clear();

            int totalWeight = CollectAvailableProps(level);

            if (_availableProps.Count == 0 || totalWeight <= 0)
            {
                Debug.LogWarning(
                    $"No environment props available for level {level} " +
                    $"in biome '{_biome.Name}'.",
                    _logContext);

                return;
            }

            if (TryGetOffsets(out float innerOffset, out float outerOffset) == false)
            {
                return;
            }

            int blockCount = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    trackLength / _layout.BlockLength));

            float actualBlockLength = trackLength / blockCount;

            float trackStartZ = -trackLength * 0.5f;

            for (int blockIndex = 0; blockIndex < blockCount; blockIndex++)
            {
                int propCount = random.Next(
                    _layout.MinPropsPerBlock,
                    _layout.MaxPropsPerBlock + 1);

                if (propCount <= 0)
                {
                    continue;
                }

                float slotLength = actualBlockLength / propCount;

                bool firstPropOnLeft = NextBool(random);

                float blockStart = trackStartZ + blockIndex * actualBlockLength;

                for (int slotIndex = 0; slotIndex < propCount; slotIndex++)
                {
                    PropPlacementContext context = new()
                    {
                        EnvironmentRoot = environmentRoot,
                        BlockStart = blockStart,
                        SlotIndex = slotIndex,
                        SlotLength = slotLength,
                        InnerOffset = innerOffset,
                        OuterOffset = outerOffset,
                        FirstPropOnLeft = firstPropOnLeft,
                        TotalWeight = totalWeight,
                        Random = random
                    };

                    PlaceProp(context);
                }
            }
        }

        public void ReleaseProps()
        {
            foreach (ComponentPool<Transform> pool in _pools.Values)
            {
                pool.Reset();
            }

            _spawnedProps.Clear();
        }

        private int CollectAvailableProps(int level)
        {
            _availableProps.Clear();

            int totalWeight = 0;

            if (_biome.Props == null)
            {
                return totalWeight;
            }

            foreach (EnvironmentPropDefinition prop in _biome.Props)
            {
                if (prop == null || prop.IsAvailable(level) == false)
                {
                    continue;
                }

                _availableProps.Add(prop);
                totalWeight += prop.SelectionWeight;
            }

            return totalWeight;
        }

        private bool TryGetOffsets(out float innerOffset, out float outerOffset)
        {
            innerOffset = _trackHalfWidth + _layout.PropTrackClearance;

            float groundOuterOffset =
                _trackHalfWidth +
                _layout.SideGroundWidth -
                _layout.PropOuterMargin;

            outerOffset = Mathf.Min(
                innerOffset + _layout.PropBandWidth,
                groundOuterOffset);

            if (outerOffset > innerOffset)
            {
                return true;
            }

            Debug.LogWarning(
                $"Environment prop band is too narrow " +
                $"in biome '{_biome.Name}'.",
                _logContext);

            return false;
        }

        private void PlaceProp(PropPlacementContext context)
        {
            bool placeOnLeft = GetSide(context.SlotIndex, context.FirstPropOnLeft, context.Random);

            EnvironmentPropDefinition prop = SelectProp(_availableProps, context.TotalWeight, context.Random);

            if (prop == null)
            {
                return;
            }

            if (prop.HasLocalBounds == false)
            {
                Debug.LogWarning($"Prop '{prop.Prefab.name}' has no baked bounds, skipped.", _logContext);
                return;
            }

            float side = placeOnLeft ? -1f : 1f;

            Quaternion rotation = GetPropRotation(prop, side, context.Random);

            float uniformScale = NextFloat(
                context.Random,
                _layout.PropScaleRange.x,
                _layout.PropScaleRange.y);

            Vector3 scale = prop.Prefab.transform.localScale * uniformScale;

            bool alignToTrack = _layout.UseBoundsForPlacement || prop.UseBoundsForPlacement;

            float longitudinal =
                context.BlockStart +
                (context.SlotIndex + 0.5f) *
                context.SlotLength;

            for (int attempt = 0; attempt < _layout.MaxPlacementAttempts; attempt++)
            {
                float jitter = NextFloat(
                    context.Random,
                    -context.SlotLength * _layout.PropJitter,
                    context.SlotLength * _layout.PropJitter);

                float lateral = NextFloat(
                    context.Random,
                    context.InnerOffset,
                    context.OuterOffset);

                float targetZ = longitudinal + jitter;

                Vector3 position = new(
                    side * lateral,
                    _layout.PropSurfaceOffset,
                    targetZ);

                Bounds bounds =
                    EnvironmentBoundsUtility.TransformBounds(
                        prop.LocalBounds,
                        position,
                        rotation,
                        scale);

                Bounds placementBounds = ExpandBoundsXZ(bounds, _horizontalBoundsMultiplier);

                if (alignToTrack)
                {
                    AlignBoundsToTrack(
                        ref position,
                        ref placementBounds,
                        side,
                        targetZ);
                }

                if (HasOverlap(placementBounds))
                {
                    continue;
                }

                Transform instanceTransform = SpawnProp(
                    prop.Prefab,
                    context.EnvironmentRoot,
                    position,
                    rotation,
                    scale);

                _spawnedProps.Add(
                    new SpawnedProp(
                        instanceTransform,
                        prop.LocalBounds));

                _placedProps.Add(
                    new PropFootprint(placementBounds));

                return;
            }
         }

        private Transform SpawnProp(
            GameObject prefab,
            Transform environmentRoot,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale)
        {
            Transform instanceTransform = AcquireProp(prefab);

            instanceTransform.SetParent(environmentRoot, false);

            instanceTransform.localPosition = position;
            instanceTransform.localRotation = rotation;
            instanceTransform.localScale = scale;

            return instanceTransform;
        }

        private Transform AcquireProp(GameObject prefab)
        {
            if (_pools.TryGetValue(prefab, out ComponentPool<Transform> pool) == false)
            {
                pool = new ComponentPool<Transform>(prefab.transform, _poolRoot);

                _pools.Add(prefab, pool);
            }

            return pool.Get();
        }

        private Quaternion GetPropRotation(EnvironmentPropDefinition prop, float side, Random random)
        {
            if (_layout.FaceTrack)
            {
                Vector3 inwardDirection = -Vector3.right * side;

                return Quaternion.LookRotation(inwardDirection, Vector3.up) *
                    Quaternion.Euler(0f, prop.FacadeYawOffset, 0f);
            }

            float randomYaw = _layout.RandomYaw ? NextFloat(random, 0f, 360f) : 0f;

            return Quaternion.Euler(0f, randomYaw, 0f);
        }

        private void AlignBoundsToTrack(
            ref Vector3 position,
            ref Bounds bounds,
            float side,
            float longitudinal)
        {
            float nearestX = side < 0f
                ? bounds.max.x
                : bounds.min.x;

            float targetX =
                side *
                (_trackHalfWidth +
                 _layout.PropTrackClearance);

            Vector3 shift = new(
                targetX - nearestX,
                _layout.PropSurfaceOffset - bounds.min.y,
                longitudinal - bounds.center.z);

            position += shift;
            bounds.center += shift;
        }

        private bool HasOverlap(Bounds candidateBounds)
        {
            PropFootprint candidate = new(candidateBounds);

            foreach (PropFootprint placedProp in _placedProps)
            {
                if (candidate.Intersects(placedProp, _layout.PropSpacing))
                {
                    return true;
                }
            }

            return false;
        }

        private static Bounds ExpandBoundsXZ(Bounds bounds, float multiplier)
        {
            if (multiplier <= 1f)
            {
                return bounds;
            }

            Vector3 size = bounds.size;

            size.x *= multiplier;
            size.z *= multiplier;

            bounds.size = size;

            return bounds;
        }

        private static bool GetSide(int slotIndex, bool firstPropOnLeft, Random random)
        {
            if (slotIndex == 0)
            {
                return firstPropOnLeft;
            }

            if (slotIndex == 1)
            {
                return !firstPropOnLeft;
            }

            return NextBool(random);
        }

        private static EnvironmentPropDefinition SelectProp(
            List<EnvironmentPropDefinition> props,
            int totalWeight,
            Random random)
        {
            int roll = random.Next(totalWeight);

            foreach (EnvironmentPropDefinition prop in props)
            {
                roll -= prop.SelectionWeight;

                if (roll < 0)
                {
                    return prop;
                }
            }

            return null;
        }

        private static float NextFloat(Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        private static bool NextBool(Random random)
        {
            return random.Next(2) == 0;
        }
    }
}