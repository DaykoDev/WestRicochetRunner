using DG.Tweening;
using System;
using UnityEngine;

namespace WestRicochet.Infrastructure.Persistence
{
    public sealed class CompositeProgressStorage : IProgressStorage, IDisposable
    {
        private const float CloudLoadTimeoutSeconds = 5f;
        private const float CloudRetryDelaySeconds = 10f;
        private const int MaxCloudRetries = 3;

        private readonly IProgressStorage _localStorage;
        private readonly IProgressStorage _cloudStorage;

        private PlayerSaveData _lastSavedData;
        private long _currentRevision;
        private int _cloudRetries;

        private bool _cloudSnapshotConfirmed;
        private bool _cloudWriteBlockedForSession;
        private bool _cloudRetryLimitWarningLogged;
        private bool _isDisposed;
        private long _bootRevision;

        private Tween _loadTimeout;
        private Tween _retryTween;

        private bool CanWriteCloud =>
            _isDisposed == false
            && _cloudSnapshotConfirmed
            && _cloudWriteBlockedForSession == false;

        public CompositeProgressStorage(IProgressStorage localStorage, IProgressStorage cloudStorage)
        {
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));

            _cloudStorage = cloudStorage ?? throw new ArgumentNullException(nameof(cloudStorage));
        }

        public void Load(Action<PlayerSaveData> onCompleted)
        {
            if (_isDisposed || onCompleted == null)
            {
                return;
            }

            PlayerSaveData localData = null;
            PlayerSaveData cloudData = null;

            bool localCompleted = false;
            bool cloudCompleted = false;
            bool completed = false;

            CancelLoadTimeout();
            CancelCloudRetry();

            _localStorage.Load(data =>
            {
                localData = data;
                localCompleted = true;

                CompleteLoadIfReady();
            });

            _loadTimeout = DOVirtual.DelayedCall(
                CloudLoadTimeoutSeconds,
                () =>
                {
                    _loadTimeout = null;

                    if (completed || _isDisposed || cloudCompleted)
                    {
                        return;
                    }

                    Debug.LogWarning(
                        "CompositeProgressStorage: cloud load timed out. " +
                        "Using local save. Cloud writes are temporarily blocked.");

                    cloudData = null;
                    _cloudSnapshotConfirmed = false;
                    cloudCompleted = true;

                    CompleteLoadIfReady();
                    ScheduleCloudRetry();
                },
                ignoreTimeScale: true);

            _cloudStorage.Load(data =>
            {
                if (_isDisposed)
                {
                    return;
                }

                if (cloudCompleted)
                {
                    OnLateCloudArrived(data);
                    return;
                }

                cloudData = data;
                _cloudSnapshotConfirmed = data != null;
                cloudCompleted = true;

                CompleteLoadIfReady();

                if (data == null)
                {
                    ScheduleCloudRetry();
                }
            });

            void CompleteLoadIfReady()
            {
                if (completed
                    || _isDisposed
                    || localCompleted == false
                    || cloudCompleted == false)
                {
                    return;
                }

                completed = true;

                CancelLoadTimeout();

                PlayerSaveData selectedData =
                    SelectLatest(localData, cloudData)
                    ?? new PlayerSaveData();

                _currentRevision = Math.Max(0, selectedData.SaveRevision);

                selectedData.SaveRevision = _currentRevision;

                _bootRevision = _currentRevision;
                _lastSavedData = selectedData;

                SynchronizeStorages(
                    selectedData,
                    localData,
                    cloudData);

                onCompleted.Invoke(selectedData);
            }
        }

        public void Save(PlayerSaveData data)
        {
            if (_isDisposed || data == null)
            {
                return;
            }

            long nextRevision =
                _currentRevision == long.MaxValue
                    ? long.MaxValue
                    : _currentRevision + 1;

            nextRevision = Math.Max(
                nextRevision,
                data.SaveRevision);

            _currentRevision = nextRevision;
            data.SaveRevision = nextRevision;
            _lastSavedData = data;

            _localStorage.Save(data);

            if (CanWriteCloud)
            {
                _cloudStorage.Save(data);
            }
        }

        public void Flush()
        {
            if (_isDisposed)
            {
                return;
            }

            _localStorage.Flush();

            if (CanWriteCloud)
            {
                _cloudStorage.Flush();
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            CancelLoadTimeout();
            CancelCloudRetry();

            if (_localStorage is IDisposable localDisposable)
            {
                localDisposable.Dispose();
            }

            if (_cloudStorage is IDisposable cloudDisposable)
            {
                cloudDisposable.Dispose();
            }

            _lastSavedData = null;
        }

        private static PlayerSaveData SelectLatest(PlayerSaveData localData, PlayerSaveData cloudData)
        {
            if (localData == null)
            {
                return cloudData;
            }

            if (cloudData == null)
            {
                return localData;
            }

            return localData.SaveRevision >= cloudData.SaveRevision
                ? localData
                : cloudData;
        }

        private void SynchronizeStorages(PlayerSaveData selectedData, PlayerSaveData localData, PlayerSaveData cloudData)
        {
            if (CanWriteCloud == false)
            {
                return;
            }

            try
            {
                if (ReferenceEquals(selectedData, cloudData))
                {
                    if (ReferenceEquals(localData, cloudData) == false)
                    {
                        _localStorage.Save(selectedData);
                    }

                    return;
                }

                _cloudStorage.Save(selectedData);
                _cloudStorage.Flush();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "CompositeProgressStorage: failed to synchronize " +
                    $"progress storages. {exception}");
            }
        }

        private void OnLateCloudArrived(PlayerSaveData lateCloudData)
        {
            if (_isDisposed
                || _cloudWriteBlockedForSession
                || _cloudSnapshotConfirmed)
            {
                return;
            }

            if (lateCloudData == null)
            {
                _cloudSnapshotConfirmed = false;
                ScheduleCloudRetry();
                return;
            }

            CancelCloudRetry();

            if (lateCloudData.SaveRevision > _bootRevision)
            {
                _cloudSnapshotConfirmed = false;
                _cloudWriteBlockedForSession = true;

                Debug.LogWarning(
                    "CompositeProgressStorage: late cloud snapshot is newer " +
                    "than the save this session started from. " +
                    $"Cloud revision: {lateCloudData.SaveRevision}, " +
                    $"boot revision: {_bootRevision}, " +
                    $"current local revision: {_currentRevision}. " +
                    "Cloud writes are blocked for this session.");

                return;
            }

            if (_lastSavedData == null)
            {
                _cloudSnapshotConfirmed = false;

                Debug.LogWarning(
                    "CompositeProgressStorage: a compatible cloud snapshot " +
                    "arrived, but there is no local data to synchronize. " +
                    "Cloud writes remain blocked.");

                return;
            }

            _cloudSnapshotConfirmed = true;

            try
            {
                _cloudStorage.Save(_lastSavedData);
                _cloudStorage.Flush();
            }
            catch (Exception exception)
            {
                _cloudSnapshotConfirmed = false;

                Debug.LogError(
                    "CompositeProgressStorage: failed to synchronize " +
                    $"late cloud snapshot. {exception}");

                ScheduleCloudRetry();
            }
        }

        private void ScheduleCloudRetry()
        {
            if (_isDisposed
                || _cloudWriteBlockedForSession
                || _cloudSnapshotConfirmed
                || _retryTween != null)
            {
                return;
            }

            if (_cloudRetries >= MaxCloudRetries)
            {
                LogCloudRetryLimitReached();
                return;
            }

            _cloudRetries++;

            _retryTween = DOVirtual.DelayedCall(
                CloudRetryDelaySeconds,
                RequestCloudRetry,
                ignoreTimeScale: true);
        }

        private void RequestCloudRetry()
        {
            _retryTween = null;

            if (_isDisposed
                || _cloudWriteBlockedForSession
                || _cloudSnapshotConfirmed)
            {
                return;
            }

            _cloudStorage.Load(OnLateCloudArrived);

            ScheduleCloudRetry();
        }

        private void LogCloudRetryLimitReached()
        {
            if (_cloudRetryLimitWarningLogged)
            {
                return;
            }

            _cloudRetryLimitWarningLogged = true;

            Debug.LogWarning(
                "CompositeProgressStorage: cloud retry limit reached. " +
                "Cloud writes remain blocked unless a pending request " +
                "returns a compatible snapshot. Local saving remains active.");
        }

        private void CancelLoadTimeout()
        {
            _loadTimeout?.Kill();
            _loadTimeout = null;
        }

        private void CancelCloudRetry()
        {
            _retryTween?.Kill();
            _retryTween = null;
        }
    }
}