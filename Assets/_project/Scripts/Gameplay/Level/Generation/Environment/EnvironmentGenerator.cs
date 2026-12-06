using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public sealed class EnvironmentGenerator : MonoBehaviour
    {
        private const int BiomeSeedSalt = 1001;
        private const int EffectSeedSalt = 1002;
        private const int PropSeedSalt = 1003;
        private const float MinTrackLength = 0.01f;

        [Header("Settings")]
        [SerializeField] private EnvironmentGenerationSettings _settings;

        [Header("Effects")]
        [SerializeField] private Transform _effectAnchor;

        [Header("Lighting")]
        [SerializeField] private SunLightingController _lightingController;

        private EnvironmentBiomeDefinition _currentBiome;
        private EnvironmentEffectDefinition _currentEffect;
        private GameObject _effectInstance;
        private GameObject _instanceRoot;

        private void OnDestroy()
        {
            ClearLevel();
        }

        public bool BeginLevel(int level, int seed)
        {
            ClearLevel();

            if (_settings == null)
            {
                Debug.LogError("EnvironmentGenerationSettings is missing.", this);

                return false;
            }

            if (_settings.FloorMesh == null)
            {
                Debug.LogError("Environment floor mesh is missing.", this);

                return false;
            }

            Random biomeRandom = new(
                SectionSeedUtility.Create(
                    seed,
                    0,
                    BiomeSeedSalt));

            Random effectRandom = new(
                SectionSeedUtility.Create(
                    seed,
                    0,
                    EffectSeedSalt));

            _currentBiome = _settings.SelectBiome(level, biomeRandom);

            if (ValidateCurrentBiome() == false)
            {
                _currentBiome = null;

                return false;
            }

            if (_currentBiome.OverrideLighting)
            {
                _lightingController?.Apply(_currentBiome.Lighting);
            }

            _currentEffect = _settings.SelectEffect(level, effectRandom);

            if (_currentEffect != null)
            {
                CreateEffect();
            }

            return true;
        }

        public bool GenerateLevel(
            Transform levelRoot,
            Vector3 trackStart,
            Vector3 trackEnd,
            int level,
            int levelSeed)
        {
            if (_instanceRoot != null)
            {
                Destroy(_instanceRoot);
                _instanceRoot = null;
            }

            if (_currentBiome == null || levelRoot == null)
            {
                return false;
            }

            Vector3 direction = trackEnd - trackStart;

            direction.y = 0f;

            float trackLength = direction.magnitude;

            if (trackLength <= MinTrackLength)
            {
                Debug.LogWarning("Cannot generate environment: track length is invalid.", this);

                return false;
            }

            Vector3 forward = direction / trackLength;

            Vector3 center = (trackStart + trackEnd) * 0.5f;

            _instanceRoot = new GameObject("Level Environment");

            Transform environmentRoot = _instanceRoot.transform;

            environmentRoot.SetParent(levelRoot, true);

            environmentRoot.SetPositionAndRotation(
                center,
                Quaternion.LookRotation(
                    forward,
                    Vector3.up));

            CreateFloor(environmentRoot, trackLength);

            Random random = new(
                SectionSeedUtility.Create(
                    levelSeed,
                    0,
                    PropSeedSalt));

            GenerateSideProps(
                environmentRoot,
                trackLength,
                level,
                random);

            return true;
        }

        public void ClearLevel()
        {
            _currentBiome = null;
            _currentEffect = null;

            if (_instanceRoot != null)
            {
                Destroy(_instanceRoot);
                _instanceRoot = null;
            }

            if (_effectInstance != null)
            {
                Destroy(_effectInstance);
                _effectInstance = null;
            }

            _lightingController?.Restore();
        }

        private void CreateFloor(Transform parent, float trackLength)
        {
            GameObject floor = new(
               "Environment Floor",
               typeof(MeshFilter),
               typeof(MeshRenderer))
            {
                name = "Environment Floor"
            };

            MeshFilter meshFilter = floor.GetComponent<MeshFilter>();

            meshFilter.sharedMesh = _settings.FloorMesh;

            MeshRenderer floorRenderer = floor.GetComponent<MeshRenderer>();

            floorRenderer.sharedMaterial = _currentBiome.FloorMaterial;

            float totalWidth =
                _settings.TrackWidth +
                _currentBiome.Layout.SideGroundWidth * 2f;

            Transform floorTransform = floor.transform;

            floorTransform.SetParent(parent, false);

            floorTransform.localPosition =
                new Vector3(
                    0f,
                    _settings.FloorSurfaceOffset,
                    -_settings.FloorStartPadding * 0.5f);

            floorTransform.localRotation =
                Quaternion.Euler(
                    90f,
                    0f,
                    0f);

            floorTransform.localScale =
                new Vector3(
                    totalWidth,
                    trackLength +
                        _settings.FloorStartPadding +
                        _settings.FloorLengthOverlap * 2f,
                    1f);

            floorRenderer.shadowCastingMode = ShadowCastingMode.Off;

            float floorLength =
                trackLength +
                _settings.FloorStartPadding +
                _settings.FloorLengthOverlap * 2f;
        }

        private void GenerateSideProps(
            Transform environmentRoot,
            float trackLength,
            int level,
            Random random)
        {
            EnvironmentBiomeLayoutSettings layout = _currentBiome.Layout;

            List<EnvironmentPropDefinition> availableProps = new();

            int totalWeight = 0;

            if (_currentBiome.Props != null)
            {
                foreach (EnvironmentPropDefinition prop in _currentBiome.Props)
                {
                    if (prop == null || prop.IsAvailable(level) == false)
                    {
                        continue;
                    }

                    availableProps.Add(prop);
                    totalWeight += prop.SelectionWeight;
                }
            }

            if (availableProps.Count == 0 || totalWeight <= 0)
            {
                Debug.LogWarning(
                    $"No environment props available for level {level} " +
                    $"in biome '{_currentBiome.Name}'.",
                    this);

                return;
            }

            float trackHalfWidth = _settings.TrackWidth * 0.5f;

            float innerOffset = trackHalfWidth + layout.PropTrackClearance;

            float groundOuterOffset =
                trackHalfWidth +
                layout.SideGroundWidth -
                layout.PropOuterMargin;

            float outerOffset = Mathf.Min(
                innerOffset +
                    layout.PropBandWidth,
                groundOuterOffset);

            if (outerOffset <= innerOffset)
            {
                Debug.LogWarning(
                    $"Environment prop band is too narrow " +
                    $"in biome '{_currentBiome.Name}'.",
                    this);

                return;
            }

            int minProps = layout.MinPropsPerBlock;
            int maxProps = layout.MaxPropsPerBlock;

            int blockCount = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    trackLength /
                    layout.BlockLength));

            float actualBlockLength = trackLength / blockCount;

            float trackStart = -trackLength * 0.5f;

            for (int blockIndex = 0; blockIndex < blockCount; blockIndex++)
            {
                int propCount = random.Next(
                    minProps,
                    maxProps + 1);

                float slotLength = actualBlockLength / propCount;

                bool firstPropOnLeft = NextBool(random);

                float blockStart =
                    trackStart +
                    blockIndex * actualBlockLength;

                for (int slotIndex = 0; slotIndex < propCount; slotIndex++)
                {
                    bool placeOnLeft;

                    if (slotIndex == 0)
                    {
                        placeOnLeft = firstPropOnLeft;
                    }
                    else if (slotIndex == 1)
                    {
                        placeOnLeft = !firstPropOnLeft;
                    }
                    else
                    {
                        placeOnLeft = NextBool(random);
                    }

                    EnvironmentPropDefinition prop =
                        SelectProp(
                            availableProps,
                            totalWeight,
                            random);

                    if (prop == null)
                    {
                        continue;
                    }

                    float longitudinal =
                        blockStart +
                        (slotIndex + 0.5f) *
                            slotLength;

                    float jitter = NextFloat(
                        random,
                        -slotLength *
                            layout.PropJitter,
                        slotLength *
                            layout.PropJitter);

                    float lateral = NextFloat(
                        random,
                        innerOffset,
                        outerOffset);

                    float side = placeOnLeft ? -1f : 1f;

                    Vector3 localPosition = new(
                        side * lateral,
                        layout.PropSurfaceOffset,
                        longitudinal + jitter);

                    GameObject instance = Instantiate(prop.Prefab, environmentRoot);

                    instance.transform.localPosition = localPosition;

                    float yaw =
                        layout.RandomYaw
                            ? NextFloat(
                                random,
                                0f,
                                360f)
                            : 0f;

                    instance.transform.localRotation =
                        Quaternion.Euler(
                            0f,
                            yaw,
                            0f);

                    float uniformScale = NextFloat(
                        random,
                        layout.PropScaleRange.x,
                        layout.PropScaleRange.y);

                    instance.transform.localScale =
                        prop.Prefab.transform.localScale *
                        uniformScale;
                }
            }
        }

        private void CreateEffect()
        {
            if (_currentEffect.OverrideLighting)
            {
                _lightingController?.Apply(_currentEffect.Lighting);
            }

            if (_currentEffect.Prefab == null)
            {
                return;
            }

            Transform anchor =
                _currentEffect.FollowTarget &&
                _effectAnchor != null
                    ? _effectAnchor
                    : transform;

            _effectInstance = Instantiate(
                _currentEffect.Prefab,
                anchor);

            Transform effectTransform = _effectInstance.transform;

            effectTransform.localPosition = _currentEffect.TargetOffset;

            effectTransform.localRotation = _currentEffect.Prefab.transform.localRotation;

            ParticleSystem[] particles =
                _effectInstance
                    .GetComponentsInChildren<ParticleSystem>(
                        true);

            foreach (ParticleSystem particle in particles)
            {
                particle.Play(true);
            }
        }

        private bool ValidateCurrentBiome()
        {
            if (_currentBiome == null)
            {
                Debug.LogError("No environment biome was selected.", this);

                return false;
            }

            EnvironmentBiomeLayoutSettings layout = _currentBiome.Layout;

            if (_currentBiome.FloorMaterial == null || layout == null)
            {
                Debug.LogError(
                    $"Biome '{_currentBiome.Name}' " +
                    "has no floor material or layout.",
                    this);

                return false;
            }

            bool hasInvalidBaseSettings =
                IsValidSize(_settings.TrackWidth) == false ||
                IsValidSize(layout.BlockLength) == false ||
                IsValidSize(layout.PropBandWidth) == false ||
                layout.SideGroundWidth < 0f;

            bool hasInvalidPropCount = layout.MaxPropsPerBlock < layout.MinPropsPerBlock;

            bool hasInvalidScale =
                IsValidSize(layout.PropScaleRange.x) == false ||
                IsValidSize(layout.PropScaleRange.y) == false ||
                layout.PropScaleRange.y < layout.PropScaleRange.x;


            if (hasInvalidBaseSettings ||
                hasInvalidPropCount ||
                hasInvalidScale)
            {
                Debug.LogError(
                    $"Biome '{_currentBiome.Name}' " +
                    "has invalid environment settings. ",
                    this);

                return false;
            }

            return true;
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

        private static bool IsValidSize(float value)
        {
            return value > 0f &&
                float.IsNaN(value) == false &&
                float.IsInfinity(value) == false;
        }

        private static float NextFloat(
            Random random,
            float min,
            float max)
        {
            return min +
                (float)random.NextDouble() *
                (max - min);
        }

        private static bool NextBool(Random random)
        {
            return random.Next(2) == 0;
        }
    }
}