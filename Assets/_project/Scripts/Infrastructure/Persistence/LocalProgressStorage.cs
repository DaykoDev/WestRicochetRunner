using System;
using UnityEngine;

namespace WestRicochet.Infrastructure.Persistence
{
    public sealed class LocalProgressStorage : IProgressStorage
    {
        private const string SaveKey = "game.player-progress.v1";

        public void Load(Action<PlayerSaveData> onCompleted)
        {
            PlayerSaveData data = null;

            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    string json = PlayerPrefs.GetString(SaveKey);

                    if (string.IsNullOrWhiteSpace(json) == false)
                    {
                        data = JsonUtility.FromJson<PlayerSaveData>(json);
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogError($"Failed to read local save: {exception.Message}");
                }
            }

            onCompleted?.Invoke(data);
        }

        public void Save(PlayerSaveData data)
        {
            if (data == null)
            {
                return;
            }

            try
            {
                string json = JsonUtility.ToJson(data);

                PlayerPrefs.SetString(SaveKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to save local progress: {exception.Message}");
            }
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}