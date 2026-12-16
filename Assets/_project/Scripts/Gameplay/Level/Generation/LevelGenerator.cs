using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Level.Generation.Environment;
using WestRicochet.Gameplay.Level.Runtime;
using WestRicochet.Gameplay.Level.Sections;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Obstacles.Spawning;
using WestRicochet.Gameplay.Run;
using WestRicochet.Gameplay.Upgrades.Spawning;

namespace WestRicochet.Gameplay.Level.Generation
{
    public sealed class LevelGenerator : MonoBehaviour
    {
        private readonly List<GameObject> _spawnedSections = new();
        private readonly List<FinishTrigger> _finishTriggers = new();

        [Header("Prepared First Level")]
        [SerializeField] private TrackSection[] _firstLevelSections;

        [Header("Sections")]
        [SerializeField] private TrackSection[] _sections;
        [SerializeField] private Transform _generatedRoot;
        [SerializeField] private ObstaclePlacer _obstaclePlacer;

        [SerializeField] private ObstacleIntroductionService _obstacleIntroductionService;
        [SerializeField] private FinalBonusObstaclePlacer _finalBonusObstaclePlacer;
        [SerializeField] private UpgradeGatePlacer _upgradeGatePlacer;

        [SerializeField] private DifficultyTiersSettings _difficultyTiers;
        [SerializeField] private EnvironmentGenerator _environmentGenerator;

        private SectionSequenceBuilder _sequenceBuilder;
        private Vector3 _buildAnchorPosition;
        private Quaternion _buildAnchorRotation;
        private Obstacle _finalBonusChest;

        public event Action Finished;
        public event Action FinalBonusCompleted;

        public float DistanceToFinish { get; private set; }

        private void Awake()
        {
            _buildAnchorPosition = transform.position;
            _buildAnchorRotation = transform.rotation;
        }

        private void OnDestroy()
        {
            ClearLevel();
        }

        public bool BuildLevel(
            int level,
            int seed,
            RunModifiers modifiers)
        {
            ClearLevel();

            if (ValidateReferences() == false)
            {
                return false;
            }

            if (TryBuildSequence(
                    level,
                    seed,
                    out List<TrackSection> sequence) == false)
            {
                return false;
            }

            _obstaclePlacer.BeginRun();

            if (_environmentGenerator.BeginLevel(level, seed) == false)
            {
                return FailBuild();
            }

            if (TrySpawnSections(
                    sequence,
                    level,
                    seed,
                    modifiers,
                    out Vector3 trackEndPosition,
                    out float trackLength) == false)
            {
                return FailBuild();
            }

            if (_environmentGenerator.GenerateLevel(
                    _generatedRoot,
                    _buildAnchorPosition,
                    trackEndPosition,
                    level,
                    seed,
                    _obstaclePlacer.RegularObstacles) == false)
            {
                return FailBuild();
            }

            float incomeMultiplier =
                modifiers != null
                    ? modifiers.IncomeMultiplier
                    : 1f;

            if (_obstaclePlacer.DistributeRewards(
                    level,
                    incomeMultiplier) == false)
            {
                return FailBuild();
            }

            DistanceToFinish = trackLength;

            return true;
        }

        public void ClearLevel()
        {
            _environmentGenerator?.ClearLevel();

            if (_finalBonusChest != null)
            {
                _finalBonusChest.Defeated -= OnFinalBonusChestDestroyed;
                _finalBonusChest = null;
            }

            _obstaclePlacer?.ReleaseObstacles();

            foreach (FinishTrigger trigger in _finishTriggers)
            {
                if (trigger != null)
                {
                    trigger.Reached -= OnFinishReached;
                }
            }

            _finishTriggers.Clear();

            foreach (GameObject section in _spawnedSections)
            {
                if (section != null)
                {
                    Destroy(section);
                }
            }

            _spawnedSections.Clear();
            DistanceToFinish = 0f;
        }

        public void SetBouncePlaying(bool isPlaying)
        {
            _environmentGenerator?.SetBouncePlaying(isPlaying);
        }

        private bool ValidateReferences()
        {
            if (_generatedRoot == null ||
                _obstaclePlacer == null ||
                _obstacleIntroductionService == null ||
                _finalBonusObstaclePlacer == null ||
                _upgradeGatePlacer == null ||
                _difficultyTiers == null ||
                _environmentGenerator == null)
            {
                Debug.LogError(
                    "LevelGenerator references are missing.",
                    this);

                return false;
            }

            if (_sections == null || _sections.Length == 0)
            {
                Debug.LogError(
                    "Track sections are not assigned.",
                    this);

                return false;
            }

            return true;
        }

        private bool TryBuildSequence(
            int level,
            int seed,
            out List<TrackSection> sequence)
        {
            sequence = null;

            _sequenceBuilder ??= new SectionSequenceBuilder(_sections);

            List<TrackSection> introductions = _obstacleIntroductionService.GetSections(level);

            bool usePreparedFirstLevel =
                level == 1 &&
                _firstLevelSections != null &&
                _firstLevelSections.Length > 0;

            if (usePreparedFirstLevel)
            {
                sequence = new List<TrackSection>(
                    _firstLevelSections);
            }
            else
            {
                try
                {
                    int challengeBlockCount = _difficultyTiers.GetChallengeBlockCount(level);

                    sequence = _sequenceBuilder.Build(
                        level,
                        seed,
                        challengeBlockCount);
                }
                catch (ArgumentOutOfRangeException exception)
                {
                    Debug.LogError($"Invalid level generation arguments: {exception.Message}", this);

                    return false;
                }
                catch (InvalidOperationException exception)
                {
                    Debug.LogError($"Failed to build level sequence: {exception.Message}", this);

                    return false;
                }
            }

            if (_obstacleIntroductionService.TryInsertBeforeFirstSafe(
                    sequence,
                    introductions,
                    level,
                    out string introductionError) == false)
            {
                Debug.LogError(introductionError, this);

                return false;
            }

            return true;
        }

        private bool TrySpawnSections(
            IReadOnlyList<TrackSection> sequence,
            int level,
            int seed,
            RunModifiers modifiers,
            out Vector3 trackEndPosition,
            out float trackLength)
        {
            Vector3 nextPosition = _buildAnchorPosition;
            Quaternion nextRotation = _buildAnchorRotation;

            trackEndPosition = nextPosition;
            trackLength = 0f;

            float playerPower =
                modifiers != null
                    ? modifiers.GetObstacleHealthMultiplier()
                    : 1f;

            for (int i = 0; i < sequence.Count; i++)
            {
                TrackSection section = sequence[i];

                if (section == null || section.Prefab == null)
                {
                    Debug.LogError($"Section at index {i} is null or has no prefab.", this);

                    return false;
                }

                GameObject instance = Instantiate(section.Prefab, _generatedRoot);

                TrackSectionAnchors anchors = instance.GetComponent<TrackSectionAnchors>();

                if (anchors == null ||
                    anchors.StartAnchor == null ||
                    anchors.EndAnchor == null)
                {
                    Debug.LogError($"TrackSection '{section.name}' has missing anchors.", instance);

                    Destroy(instance);

                    return false;
                }

                AlignSection(
                    instance.transform,
                    anchors.StartAnchor,
                    nextPosition,
                    nextRotation);

                _spawnedSections.Add(instance);

                if (ApplyTrackMaterials(instance) == false)
                {
                    return false;
                }

                if (section.Type == TrackSectionType.Finish)
                {
                    FinishTrigger finishTrigger = instance.GetComponentInChildren<FinishTrigger>(true);

                    if (finishTrigger == null)
                    {
                        Debug.LogError($"FinishTrigger is missing in section '{section.name}'.", instance);

                        return false;
                    }

                    trackLength += Vector3.Distance(nextPosition, finishTrigger.transform.position);

                    finishTrigger.Reached += OnFinishReached;
                    _finishTriggers.Add(finishTrigger);
                }

                if (PlaceSectionContent(
                        section,
                        instance,
                        i,
                        level,
                        seed,
                        modifiers,
                        playerPower) == false)
                {
                    return false;
                }

                if (section.Type != TrackSectionType.FinalBonus &&
                    section.Type != TrackSectionType.Finish)
                {
                    trackLength += Vector3.Distance(nextPosition, anchors.EndAnchor.position);
                }

                nextPosition = anchors.EndAnchor.position;
                nextRotation = anchors.EndAnchor.rotation;
            }

            trackEndPosition = nextPosition;

            return true;
        }

        private bool PlaceSectionContent(
            TrackSection section,
            GameObject instance,
            int sectionIndex,
            int level,
            int seed,
            RunModifiers modifiers,
            float playerPower)
        {
            if (section.Type == TrackSectionType.Bonus)
            {
                _upgradeGatePlacer.PlaceGates(
                    instance.transform,
                    seed,
                    sectionIndex,
                    level,
                    modifiers);
            }

            if (section.Type == TrackSectionType.FinalBonus)
            {
                _finalBonusChest =
                    _finalBonusObstaclePlacer.Place(
                        instance.transform,
                        level,
                        playerPower);

                if (_finalBonusChest == null)
                {
                    Debug.LogError($"Failed to place FinalBonus chest in section '{section.name}'.", instance);

                    return false;
                }

                _finalBonusChest.Defeated += OnFinalBonusChestDestroyed;

                return true;
            }

            _obstaclePlacer.PlaceObstacles(
                instance.transform,
                level,
                section.Type,
                seed,
                sectionIndex,
                playerPower);

            return true;
        }

        private bool ApplyTrackMaterials(GameObject sectionInstance)
        {
            if (sectionInstance == null)
            {
                Debug.LogError("Cannot apply track materials: section instance is null.", this);

                return false;
            }

            if (_environmentGenerator.TryGetTrackMaterials(
                    out Material trackMaterial,
                    out Material curbMaterial) == false)
            {
                Debug.LogError(
                    "Cannot apply track materials: " +
                    "current biome has no valid track materials.",
                    this);

                return false;
            }

            TrackSectionVisuals visuals = sectionInstance.GetComponent<TrackSectionVisuals>();

            if (visuals == null)
            {
                Debug.LogError(
                    $"TrackSectionVisuals is missing in section " +
                    $"'{sectionInstance.name}'.",
                    sectionInstance);

                return false;
            }

            visuals.ApplyMaterials(trackMaterial, curbMaterial);

            return true;
        }

        private bool FailBuild()
        {
            ClearLevel();

            return false;
        }

        private static void AlignSection(
            Transform sectionRoot,
            Transform startAnchor,
            Vector3 targetPosition,
            Quaternion targetRotation)
        {
            Vector3 localPosition = sectionRoot.InverseTransformPoint(startAnchor.position);
            Quaternion localRotation = Quaternion.Inverse(sectionRoot.rotation) * startAnchor.rotation;

            Quaternion rootRotation = targetRotation * Quaternion.Inverse(localRotation);
            sectionRoot.rotation = rootRotation;
            sectionRoot.position = targetPosition - rootRotation * localPosition;
        }

        private void OnFinishReached()
        {
            Finished?.Invoke();
        }

        private void OnFinalBonusChestDestroyed(Obstacle chest)
        {
            if (chest != _finalBonusChest)
            {
                return;
            }

            _finalBonusChest.Defeated -= OnFinalBonusChestDestroyed;

            _finalBonusChest = null;

            FinalBonusCompleted?.Invoke();
        }
    }
}