using DG.Tweening;
using System;
using UnityEngine;

namespace WestRicochet.Infrastructure.Persistence
{
    public sealed class CompositeProgressStorage : IProgressStorage, IDisposable
    {
        private const float CloudLoadTimeoutSeconds = 5f;

        private readonly IProgressStorage _localStorage;
        private readonly IProgressStorage _cloudStorage;

        private long _currentRevision;
        private bool _isDisposed;
        private Tween _loadTimeout;

        public CompositeProgressStorage(
            IProgressStorage localStorage,
            IProgressStorage cloudStorage)
        {
            _localStorage = localStorage ??
                throw new ArgumentNullException(
                    nameof(localStorage));

            _cloudStorage = cloudStorage ??
                throw new ArgumentNullException(
                    nameof(cloudStorage));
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

            _loadTimeout?.Kill();
            _loadTimeout = null;

            _localStorage.Load(data =>
            {
                localData = data;
                localCompleted = true;

                TryCompleteLoad();
            });

            _loadTimeout = DOVirtual.DelayedCall(
                CloudLoadTimeoutSeconds,
                () =>
                {
                    if (completed || _isDisposed)
                    {
                        return;
                    }

                    Debug.LogWarning(
                        "CompositeProgressStorage: cloud load timed out. " +
                        "Using local save.");

                    cloudData = null;
                    cloudCompleted = true;

                    TryCompleteLoad();
                },
                ignoreTimeScale: true);

            _cloudStorage.Load(data =>
            {
                cloudData = data;
                cloudCompleted = true;

                TryCompleteLoad();
            });

            void TryCompleteLoad()
            {
                if (completed ||
                    _isDisposed ||
                    localCompleted == false ||
                    cloudCompleted == false)
                {
                    return;
                }

                completed = true;

                _loadTimeout?.Kill();
                _loadTimeout = null;

                PlayerSaveData selectedData =
                    SelectLatest(localData, cloudData);

                selectedData ??= new PlayerSaveData();

                _currentRevision = Math.Max(
                    0,
                    selectedData.SaveRevision);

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

            _localStorage.Save(data);
            _cloudStorage.Save(data);
        }

        public void Flush()
        {
            if (_isDisposed)
            {
                return;
            }

            _localStorage.Flush();
            _cloudStorage.Flush();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            _loadTimeout?.Kill();
            _loadTimeout = null;

            if (_localStorage is IDisposable localDisposable)
            {
                localDisposable.Dispose();
            }

            if (_cloudStorage is IDisposable cloudDisposable)
            {
                cloudDisposable.Dispose();
            }
        }

        private static PlayerSaveData SelectLatest(
            PlayerSaveData localData,
            PlayerSaveData cloudData)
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

        private void SynchronizeStorages(
            PlayerSaveData selectedData,
            PlayerSaveData localData,
            PlayerSaveData cloudData)
        {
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
                    "Failed to synchronize progress storages: " +
                    exception.Message);
            }
        }
    }
}