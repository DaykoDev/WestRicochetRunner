using System;
using UnityEngine;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Infrastructure.Persistence;

namespace WestRicochet.Meta.Milestones
{
    public sealed class MilestoneService
    {
        private const int MaxSupportedStage = int.MaxValue;

        private readonly MilestoneTrackDefinition[] _tracks;
        private readonly MilestoneDefinition[] _currentDefinitions;

        private readonly Wallet _wallet;
        private readonly int[] _progress;
        private readonly int[] _claimedStages;

        private int _claimableCount;

        public MilestoneService(
            PlayerSaveData saveData,
            MilestoneCatalog catalog,
            Wallet wallet)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            int trackCount = Enum.GetValues(typeof(MilestoneType)).Length;

            _tracks = new MilestoneTrackDefinition[trackCount];

            _currentDefinitions = new MilestoneDefinition[trackCount];

            _progress = new int[trackCount];
            _claimedStages = new int[trackCount];

            RegisterTracks(catalog);

            if (saveData != null)
            {
                LoadProgress(saveData);
                LoadClaimedStages(saveData);
            }

            RebuildDefinitions();
            RecountClaimable();
        }

        public event Action Changed;
        public event Action RewardClaimed;

        public int ClaimableCount => _claimableCount;

        public MilestoneDefinition GetCurrentDefinition(MilestoneType type)
        {
            return _currentDefinitions[(int)type];
        }

        public int GetProgress(MilestoneType type)
        {
            return _progress[(int)type];
        }

        public int GetClaimedStageCount(MilestoneType type)
        {
            return _claimedStages[(int)type];
        }

        public bool CanClaim(MilestoneType type)
        {
            MilestoneDefinition definition = GetCurrentDefinition(type);

            return definition != null &&
                   definition.Stage < MaxSupportedStage &&
                   GetProgress(type) >= definition.TargetValue;
        }

        public void AddProgress(MilestoneType type, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int index = (int)type;

            _progress[index] = (int)Math.Min(
                int.MaxValue,
                (long)_progress[index] + amount);

            RecountClaimable();

            Changed?.Invoke();
        }

        public void RemoveProgress(MilestoneType type, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int index = (int)type;

            _progress[index] = Math.Max(
                0,
                _progress[index] - amount);

            RecountClaimable();

            Changed?.Invoke();
        }

        public bool TryClaim(MilestoneType type)
        {
            if (CanClaim(type) == false)
            {
                return false;
            }

            int index = (int)type;

            MilestoneDefinition definition = GetCurrentDefinition(type);

            _claimedStages[index] = definition.Stage + 1;
            _progress[index] = 0;

            if (definition.CoinReward > 0)
            {
                _wallet.Add(definition.CoinReward);
            }

            RebuildDefinition(index);
            RecountClaimable();

            RewardClaimed?.Invoke();
            Changed?.Invoke();

            return true;
        }

        public void WriteTo(PlayerSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            data.TotalMilestoneProgress = new int[_progress.Length];

            Array.Copy(
                _progress,
                data.TotalMilestoneProgress,
                _progress.Length);

            data.ClaimedMilestoneStages = new int[_claimedStages.Length];

            Array.Copy(
                _claimedStages,
                data.ClaimedMilestoneStages,
                _claimedStages.Length);
        }

        public void ResetAll()
        {
            Array.Clear(_progress, 0, _progress.Length);

            Array.Clear(
                _claimedStages,
                0,
                _claimedStages.Length);

            RebuildDefinitions();
            RecountClaimable();

            Changed?.Invoke();
        }

        private void RegisterTracks(MilestoneCatalog catalog)
        {
            if (catalog.Tracks == null)
            {
                return;
            }

            foreach (MilestoneTrackDefinition track in catalog.Tracks)
            {
                if (track == null)
                {
                    continue;
                }

                int index = (int)track.Type;

                if (index < 0 || index >= _tracks.Length)
                {
                    Debug.LogError(
                        $"MilestoneService: invalid milestone type " +
                        $"{track.Type}.");

                    continue;
                }

                if (_tracks[index] != null)
                {
                    Debug.LogError(
                        $"MilestoneService: duplicate track for " +
                        $"{track.Type}. The first track is kept.");

                    continue;
                }

                _tracks[index] = track;
            }
        }

        private void LoadProgress(PlayerSaveData saveData)
        {
            if (saveData.TotalMilestoneProgress != null)
            {
                int count = Math.Min(
                    _progress.Length,
                    saveData.TotalMilestoneProgress.Length);

                for (int i = 0; i < count; i++)
                {
                    _progress[i] = Math.Max(
                        0,
                        saveData.TotalMilestoneProgress[i]);
                }

                return;
            }
        }

        private void LoadClaimedStages(PlayerSaveData saveData)
        {
            if (saveData.ClaimedMilestoneStages == null)
            {
                return;
            }

            int count = Math.Min(
                _claimedStages.Length,
                saveData.ClaimedMilestoneStages.Length);

            for (int i = 0; i < count; i++)
            {
                _claimedStages[i] = Math.Max(
                    0,
                    saveData.ClaimedMilestoneStages[i]);
            }
        }

        private void RebuildDefinitions()
        {
            for (int i = 0; i < _currentDefinitions.Length; i++)
            {
                RebuildDefinition(i);
            }
        }

        private void RebuildDefinition(int index)
        {
            MilestoneTrackDefinition track = _tracks[index];

            _currentDefinitions[index] = track?.CreateDefinition(_claimedStages[index]);
        }

        private void RecountClaimable()
        {
            int count = 0;

            for (int i = 0; i < _currentDefinitions.Length; i++)
            {
                if (CanClaim((MilestoneType)i))
                {
                    count++;
                }
            }

            _claimableCount = count;
        }
    }
}