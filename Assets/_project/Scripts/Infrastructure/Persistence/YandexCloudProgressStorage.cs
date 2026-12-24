using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

namespace WestRicochet.Infrastructure.Persistence
{
    public sealed class YandexCloudProgressStorage : IProgressStorage, IDisposable
    {
        private readonly List<Action<PlayerSaveData>> _pendingLoads = new();

        private bool _isSubscribed;
        private bool _isDisposed;
        private bool _loadStarted;
        private string _latestJson;

        public void Load(Action<PlayerSaveData> onCompleted)
        {
            if (_isDisposed || onCompleted == null)
            {
                return;
            }

            if (_loadStarted)
            {
                Debug.LogError(
                    "CompositeProgressStorage: Load called more than once. " +
                    "The storage keeps a single load state per session.");

                return;
            }

            _loadStarted = true;

            if (YG2.isSDKEnabled)
            {
                onCompleted.Invoke(ReadSave());
                return;
            }

            if (_pendingLoads.Contains(onCompleted) == false)
            {
                _pendingLoads.Add(onCompleted);
            }

            SubscribeToSdkData();
        }

        public void Save(PlayerSaveData data)
        {
            if (_isDisposed || data == null)
            {
                return;
            }

            try
            {
                _latestJson = JsonUtility.ToJson(data);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "YandexCloudProgressStorage: failed to serialize " +
                    $"save data. {exception}");

                return;
            }

            ApplyLatestJson();
        }

        public void Flush()
        {
            if (_isDisposed)
            {
                return;
            }

            if (ApplyLatestJson() == false)
            {
                return;
            }

            YG2.SaveProgress();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            UnsubscribeFromSdkData();
            _pendingLoads.Clear();

            _latestJson = null;
        }

        private bool ApplyLatestJson()
        {
            if (_latestJson == null
                || YG2.isSDKEnabled == false
                || YG2.saves == null)
            {
                return false;
            }

            YG2.saves.ProgressJson = _latestJson;
            return true;
        }

        private PlayerSaveData ReadSave()
        {
            try
            {
                if (YG2.saves == null)
                {
                    Debug.LogWarning(
                        "YandexCloudProgressStorage: SDK save data is " +
                        "unavailable. Cloud state is unknown.");

                    return null;
                }

                string json = YG2.saves.ProgressJson;

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new PlayerSaveData();
                }

                PlayerSaveData data =
                    JsonUtility.FromJson<PlayerSaveData>(json);

                if (data == null)
                {
                    Debug.LogError(
                        "YandexCloudProgressStorage: deserialized cloud " +
                        "save is null. Cloud state is unknown.");
                }

                return data;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "YandexCloudProgressStorage: failed to deserialize " +
                    $"save data. Cloud state is unknown. {exception}");

                return null;
            }
        }

        private void SubscribeToSdkData()
        {
            if (_isSubscribed || _isDisposed)
            {
                return;
            }

            YG2.onGetSDKData += OnSdkDataReceived;
            _isSubscribed = true;
        }

        private void UnsubscribeFromSdkData()
        {
            if (_isSubscribed == false)
            {
                return;
            }

            YG2.onGetSDKData -= OnSdkDataReceived;
            _isSubscribed = false;
        }

        private void OnSdkDataReceived()
        {
            if (_isDisposed)
            {
                return;
            }

            UnsubscribeFromSdkData();

            List<Action<PlayerSaveData>> callbacks = new(_pendingLoads);
            _pendingLoads.Clear();

            PlayerSaveData data = ReadSave();

            foreach (Action<PlayerSaveData> callback in callbacks)
            {
                callback?.Invoke(data);
            }
        }
    }
}