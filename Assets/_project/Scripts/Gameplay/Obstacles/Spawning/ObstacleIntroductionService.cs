using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Level.Sections;

namespace WestRicochet.Gameplay.Obstacles.Spawning
{
    public sealed class ObstacleIntroductionService : MonoBehaviour
    {
        [SerializeField] private ObstacleFactory _obstacleFactory;

        public List<TrackSection> GetSections(int level)
        {
            List<TrackSection> result = new();

            if (_obstacleFactory == null)
            {
                Debug.LogError("ObstacleFactory is not assigned.", this);
                return result;
            }

            if (_obstacleFactory.Entries == null)
            {
                return result;
            }

            foreach (ObstacleEntry entry in _obstacleFactory.Entries)
            {
                if (entry != null &&
                    entry.MinLevel == level &&
                    entry.IntroductionSection != null)
                {
                    result.Add(entry.IntroductionSection);
                }
            }

            return result;
        }

        public bool TryInsertBeforeFirstSafe(
            List<TrackSection> sequence,
            IReadOnlyList<TrackSection> introductionSections,
            int level,
            out string error)
        {
            error = null;

            if (sequence == null)
            {
                error = "Section sequence is not assigned.";
                return false;
            }

            if (introductionSections == null ||
                introductionSections.Count == 0)
            {
                return true;
            }

            int insertionIndex = sequence.FindIndex(
                section =>
                    section != null &&
                    section.Type == TrackSectionType.Safe);

            if (insertionIndex < 0)
            {
                error =
                    "Cannot insert obstacle introductions: " +
                    "no Safe section in the sequence.";

                return false;
            }

            HashSet<TrackSection> insertedSections = new();

            foreach (TrackSection section in introductionSections)
            {
                if (section == null)
                {
                    error =
                        "One of the introduction sections is not assigned.";

                    return false;
                }

                if (section.Prefab == null ||
                    section.IsAvailableForLevel(level) == false)
                {
                    error =
                        $"Introduction section '{section.name}' " +
                        $"has no prefab or is unavailable at level {level}.";

                    return false;
                }

                if (section.Type != TrackSectionType.Safe &&
                    section.Type != TrackSectionType.Challenge)
                {
                    error =
                        $"Introduction section '{section.name}' " +
                        "must have Safe or Challenge type.";

                    return false;
                }

                if (insertedSections.Add(section) == false)
                {
                    error =
                        $"Introduction section '{section.name}' " +
                        "is assigned to more than one new obstacle.";

                    return false;
                }

                sequence.Insert(insertionIndex, section);
                insertionIndex++;
            }

            return true;
        }
    }
}