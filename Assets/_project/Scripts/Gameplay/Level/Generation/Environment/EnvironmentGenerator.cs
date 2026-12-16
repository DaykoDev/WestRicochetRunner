using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Run;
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

        [Header("Bonus Levels")]
        [SerializeField] private BonusLevelSettings _bonusLevelSettings;

        private EnvironmentBounceAnimator _bounceAnimator;
        private EnvironmentBiomeDefinition _currentBiome;
        private EnvironmentEffectDefinition _currentEffect;

        private EnvironmentEffectSpawner _effectSpawner;
        private EnvironmentPropPlacer _propPlacer;

        private GameObject _effectInstance;
        private GameObject _instanceRoot;

        private void Awake()
        {
            _effectSpawner ??= new EnvironmentEffectSpawner(
                transform,
                _effectAnchor,
                _lightingController);

            _propPlacer = new EnvironmentPropPlacer(this, transform);

            _bounceAnimator = new EnvironmentBounceAnimator();
        }

        private void Update()
        {
            _bounceAnimator?.Tick(Time.deltaTime);
        }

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

            if (_currentBiome == null)
            {
                Debug.LogError($"No environment biome was selected for level {level}.", this);

                return false;
            }

            if (_currentBiome.IsValid(
                    _settings,
                    out string validationError) == false)
            {
                Debug.LogError(
                    $"Biome '{_currentBiome.Name}' is invalid: " +
                    validationError,
                    this);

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
                _effectInstance = _effectSpawner.Spawn(_currentEffect);
            }

            return true;
        }

        public bool GenerateLevel(
            Transform levelRoot,
            Vector3 trackStart,
            Vector3 trackEnd,
            int level,
            int levelSeed,
            IReadOnlyList<Obstacle> bounceObstacles)
        {
            ReleasePropsAndDestroyRoot();

            if (_currentBiome == null)
            {
                Debug.LogError(
                    "Cannot generate environment: no valid biome. " +
                    "BeginLevel must succeed before GenerateLevel.",
                    this);

                return false;
            }

            if (levelRoot == null)
            {
                Debug.LogError("Cannot generate environment: levelRoot is null.", this);

                return false;
            }

            Vector3 direction = trackEnd - trackStart;
            direction.y = 0f;

            float trackLength = direction.magnitude;

            if (trackLength <= MinTrackLength)
            {
                Debug.LogError(
                    "Cannot generate environment: " +
                    $"track length is {trackLength}.",
                    this);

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

            EnvironmentFloorBuilder.Create(
                _settings,
                _currentBiome,
                environmentRoot,
                trackLength);

            Random random = new(
                SectionSeedUtility.Create(
                    levelSeed,
                    0,
                    PropSeedSalt));

            bool useBounce = ShouldUseBounce(level);

            float horizontalBoundsMultiplier = useBounce
                ? _bonusLevelSettings.EnvironmentBounce.MaxHorizontalScale
                : 1f;

            _propPlacer.Initialize(
                _settings,
                _currentBiome,
                horizontalBoundsMultiplier);

            _propPlacer.GenerateSideProps(
                environmentRoot,
                trackLength,
                level,
                random);

            if (useBounce)
            {
                _bounceAnimator.Prepare(
                    _propPlacer.SpawnedProps,
                    bounceObstacles,
                    _bonusLevelSettings.EnvironmentBounce);
            }

            return true;
        }
        public void SetBouncePlaying(bool isPlaying)
        {
            _bounceAnimator?.SetPlaying(isPlaying);
        }

        public bool TryGetTrackMaterials(out Material trackMaterial, out Material curbMaterial)
        {
            trackMaterial = null;
            curbMaterial = null;

            if (_currentBiome == null)
            {
                return false;
            }

            trackMaterial = _currentBiome.TrackMaterial;
            curbMaterial = _currentBiome.CurbMaterial;

            return trackMaterial != null && curbMaterial != null;
        }

        public void ClearLevel()
        {
            _currentBiome = null;
            _currentEffect = null;

            ReleasePropsAndDestroyRoot();

            if (_effectInstance != null)
            {
                Destroy(_effectInstance);
                _effectInstance = null;
            }

            _lightingController?.Restore();
        }

        private void ReleasePropsAndDestroyRoot()
        {
            _bounceAnimator?.Stop();

            _propPlacer?.ReleaseProps();

            DestroyInstanceRoot();
        }

        private void DestroyInstanceRoot()
        {
            if (_instanceRoot == null)
            {
                return;
            }

            Destroy(_instanceRoot);
            _instanceRoot = null;
        }

        private bool ShouldUseBounce(int level)
        {
            return _bonusLevelSettings != null &&
                   _bonusLevelSettings.EnvironmentBounceEnabled &&
                   _bonusLevelSettings.EnvironmentBounce != null &&
                   _bonusLevelSettings.IsBonusLevel(level);
        }
    }
}