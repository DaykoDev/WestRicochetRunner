using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Level.Runtime;
using WestRicochet.Gameplay.Level.Sections;
using WestRicochet.Gameplay.Obstacles.Core;
using WestRicochet.Gameplay.Obstacles.Spawning;
using WestRicochet.Gameplay.Rewards.Flow;
using WestRicochet.Gameplay.Run;
using WestRicochet.Gameplay.Upgrades.Spawning;

namespace WestRicochet.Gameplay.Level.Generation
{
    public class LevelGenerator : MonoBehaviour
    {
        [Header("Prepared First Level")]
        [SerializeField] private TrackSection[] _firstLevelSections;

        [Header("Sections")]
        [SerializeField] private TrackSection[] _sections;
        [SerializeField] private Transform _generatedRoot;
        [SerializeField] private ObstaclePlacer _obstaclePlacer;

        [SerializeField] private ObstacleIntroductionService _obstacleIntroductionService;
        [SerializeField] private FinalBonusObstaclePlacer _finalBonusObstaclePlacer;
        [SerializeField] private FinalBonusRewardWheel _finalBonusRewardWheel;
        [SerializeField] private UpgradeGatePlacer _upgradeGatePlacer;

        [SerializeField] private DifficultyTiersSettings _difficultyTiers;

        private readonly List<GameObject> _spawnedSections = new();
        private readonly List<FinishTrigger> _finishTriggers = new();

        private SectionSequenceBuilder _sequenceBuilder;
        private Vector3 _buildAnchorPosition;
        private Quaternion _buildAnchorRotation;
        private Obstacle _finalBonusChest;

        public event Action Finished;
        public event Action FinalBonusCompleted;

        public float TrackLength { get; private set; }

        private void Awake()
        {
            _buildAnchorPosition = transform.position;
            _buildAnchorRotation = transform.rotation;
        }

        private void OnDestroy()
        {
            ClearLevel();
        }

        public bool BuildLevel(int level, int seed, RunModifiers modifiers)
        {
            if (_generatedRoot == null ||
                _obstaclePlacer == null ||
                _obstacleIntroductionService == null ||
                _finalBonusObstaclePlacer == null ||
                _finalBonusRewardWheel == null ||
                _upgradeGatePlacer == null ||
                _difficultyTiers == null)
            {
                Debug.LogError("LevelGenerator references are missing.", this);

                return false;
            }

            if (_sections == null || _sections.Length == 0)
            {
                Debug.LogError("Track sections are not assigned.", this);

                return false;
            }

            _sequenceBuilder ??= new SectionSequenceBuilder(_sections);

            List<TrackSection> introductions = _obstacleIntroductionService.GetSections(level);

            bool usePreparedFirstLevel = level == 1 && _firstLevelSections != null && _firstLevelSections.Length > 0;

            List<TrackSection> sequence;

            if (usePreparedFirstLevel)
            {
                sequence = new List<TrackSection>(_firstLevelSections);
            }
            else
            {
                try
                {
                    sequence = _sequenceBuilder.Build(level, seed, _difficultyTiers.GetChallengeBlockCount(level));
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

            ClearLevel();
            _obstaclePlacer.BeginRun();

            Vector3 nextPosition = _buildAnchorPosition;
            Quaternion nextRotation = _buildAnchorRotation;

            float trackLength = 0f;
            float incomeMultiplier = modifiers != null ? modifiers.IncomeMultiplier : 1f;
            float playerPower = modifiers != null ? modifiers.GetObstacleHealthMultiplier() : 1f;

            for (int i = 0; i < sequence.Count; i++)
            {
                TrackSection section = sequence[i];

                GameObject instance = Instantiate(section.Prefab, _generatedRoot);
                TrackSectionAnchors anchors = instance.GetComponent<TrackSectionAnchors>();

                if (anchors == null || anchors.StartAnchor == null || anchors.EndAnchor == null)
                {
                    Debug.LogError($"TrackSection '{section.name}' has missing anchors.", instance);
                    Destroy(instance);
                    ClearLevel();

                    return false;
                }

                AlignSection(instance.transform, anchors.StartAnchor, nextPosition, nextRotation);

                _spawnedSections.Add(instance);

                if (section.Type == TrackSectionType.Finish)
                {
                    FinishTrigger finishTrigger = instance.GetComponentInChildren<FinishTrigger>(true);

                    if (finishTrigger == null)
                    {
                        Debug.LogError($"FinishTrigger is missing in section '{section.name}'.", instance);

                        ClearLevel();

                        return false;
                    }

                    trackLength += Vector3.Distance(nextPosition, finishTrigger.transform.position);

                    finishTrigger.Reached += OnFinishReached;
                    _finishTriggers.Add(finishTrigger);
                }

                if (section.Type == TrackSectionType.Bonus)
                {
                    _upgradeGatePlacer.PlaceGates(instance.transform, seed, i, modifiers);
                }

                if (section.Type == TrackSectionType.FinalBonus)
                {
                    _finalBonusChest = _finalBonusObstaclePlacer.Place(instance.transform, level, playerPower);

                    if (_finalBonusChest == null)
                    {
                        ClearLevel();
                        return false;
                    }

                    _finalBonusChest.Defeated += OnFinalBonusChestDestroyed;
                }
                else
                {
                    _obstaclePlacer.PlaceObstacles(
                        instance.transform,
                        level,
                        section.Type,
                        seed,
                        i,
                        playerPower);
                }

                if (section.Type != TrackSectionType.FinalBonus && section.Type != TrackSectionType.Finish)
                {
                    trackLength += Vector3.Distance(nextPosition, anchors.EndAnchor.position);
                }

                nextPosition = anchors.EndAnchor.position;
                nextRotation = anchors.EndAnchor.rotation;
            }

            if (_obstaclePlacer.DistributeRewards(level, incomeMultiplier) == false)
            {
                ClearLevel();
                return false;
            }

            TrackLength = trackLength;

            return true;
        }

        public void ClearLevel()
        {
            _finalBonusRewardWheel?.Cancel();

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
            TrackLength = 0f;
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
            if (_finalBonusChest != null)
            {
                _finalBonusChest.Defeated -= OnFinalBonusChestDestroyed;
                _finalBonusChest = null;
            }

            _finalBonusRewardWheel.Play(() =>
            {
                FinalBonusCompleted?.Invoke();
            });
        }
    }
}