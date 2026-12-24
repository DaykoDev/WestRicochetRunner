using System.Collections.Generic;
using UnityEngine;

namespace WestRicochet.Meta.Customization
{
    [CreateAssetMenu(
        fileName = "RevolverSkinCatalog",
        menuName = "Game/Meta/Revolver Skin Catalog")]
    public sealed class RevolverSkinCatalog : ScriptableObject
    {
        [SerializeField] private string _defaultSkinId;
        [SerializeField] private RevolverSkinDefinition[] _skins;

        public string DefaultSkinId => _defaultSkinId;
        public IReadOnlyList<RevolverSkinDefinition> Skins => _skins;

        private void OnValidate()
        {
            if (_skins == null)
            {
                return;
            }

            HashSet<string> ids = new();

            foreach (RevolverSkinDefinition skin in _skins)
            {
                if (skin == null)
                {
                    Debug.LogWarning("RevolverSkinCatalog contains an empty skin.", this);

                    continue;
                }

                if (string.IsNullOrEmpty(skin.Id))
                {
                    Debug.LogError("RevolverSkinCatalog contains a skin with an empty id.", this);

                    continue;
                }

                if (ids.Add(skin.Id) == false)
                {
                    Debug.LogError($"RevolverSkinCatalog: duplicate skin id '{skin.Id}'.", this);
                }

                if (string.IsNullOrEmpty(skin.LocalizationKey))
                {
                    Debug.LogWarning($"RevolverSkinCatalog: skin '{skin.Id}' has no localization key.", this);
                }

                ValidateShotAudio(skin);
            }

            if (string.IsNullOrEmpty(_defaultSkinId))
            {
                Debug.LogError("RevolverSkinCatalog: default skin id is not assigned.", this);

                return;
            }

            if (ids.Contains(_defaultSkinId) == false)
            {
                Debug.LogError(
                    $"RevolverSkinCatalog: default skin '{_defaultSkinId}' " +
                    "is not present in the catalog.",
                    this);
            }
        }

        private void ValidateShotAudio(RevolverSkinDefinition skin)
        {
            if (skin.ShotClips == null || skin.ShotClips.Length == 0)
            {
                Debug.LogWarning($"RevolverSkinCatalog: skin '{skin.Id}' has no shot clips.", this);

                return;
            }

            for (int i = 0; i < skin.ShotClips.Length; i++)
            {
                if (skin.ShotClips[i] == null)
                {
                    Debug.LogError(
                        $"RevolverSkinCatalog: skin '{skin.Id}' " +
                        $"has an empty shot clip at index {i}.",
                        this);
                }
            }
        }
    }
}