using System;
using System.Collections.Generic;
using UnityEngine;

namespace WestRicochet.Meta.Milestones
{
    [CreateAssetMenu(
        fileName = "MilestoneCatalog",
        menuName = "Game/Meta/Milestone Catalog")]
    public sealed class MilestoneCatalog : ScriptableObject
    {
        [SerializeField]
        private MilestoneTrackDefinition[] _tracks;

        public IReadOnlyList<MilestoneTrackDefinition> Tracks => _tracks;

        private void OnValidate()
        {
            if (_tracks == null)
            {
                return;
            }

            var registeredTypes = new HashSet<MilestoneType>();

            foreach (MilestoneTrackDefinition track in _tracks)
            {
                if (track == null)
                {
                    Debug.LogWarning(
                        "MilestoneCatalog contains an empty track.",
                        this);

                    continue;
                }

                if (registeredTypes.Add(track.Type) == false)
                {
                    Debug.LogError(
                        $"MilestoneCatalog contains duplicate track " +
                        $"for {track.Type}.",
                        this);
                }
            }

            foreach (MilestoneType type in Enum.GetValues(typeof(MilestoneType)))
            {
                if (registeredTypes.Contains(type) == false)
                {
                    Debug.LogWarning(
                        $"MilestoneCatalog has no track for {type}.",
                        this);
                }
            }
        }
    }
}