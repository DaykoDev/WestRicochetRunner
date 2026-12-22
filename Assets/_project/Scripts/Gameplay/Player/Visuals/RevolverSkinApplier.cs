using System;
using UnityEngine;
using WestRicochet.Meta.Customization;

namespace WestRicochet.Gameplay.Player.Visuals
{
    public sealed class RevolverSkinApplier : MonoBehaviour
    {
        [Serializable]
        private sealed class SkinVariant
        {
            [SerializeField] private string _skinId;

            [SerializeField] private GameObject _leftModel;
            [SerializeField] private GameObject _rightModel;

            public string SkinId => _skinId;

            public void SetActive(bool isActive)
            {
                if (_leftModel != null && _leftModel.activeSelf != isActive)
                {
                    _leftModel.SetActive(isActive);
                }

                if (_rightModel != null && _rightModel.activeSelf != isActive)
                {
                    _rightModel.SetActive(isActive);
                }
            }
        }

        [SerializeField] private SkinVariant[] _variants;

        private RevolverSkinService _skinService;

        public void Bind(RevolverSkinService skinService)
        {
            _skinService = skinService ??
                throw new ArgumentNullException(
                    nameof(skinService));

            ApplySelected();
        }

        public void ApplySelected()
        {
            ApplySkin(_skinService?.GetSelectedSkin());
        }

        public void ApplySkin(RevolverSkinDefinition skin)
        {
            if (skin == null)
            {
                return;
            }

            SkinVariant selectedVariant =
                FindVariant(skin.Id);

            if (selectedVariant == null)
            {
                Debug.LogError(
                    $"RevolverSkinApplier: model variant for " +
                    $"skin '{skin.Id}' is not assigned.",
                    this);

                return;
            }

            foreach (SkinVariant variant in _variants)
            {
                if (variant == null)
                {
                    continue;
                }

                variant.SetActive(
                    ReferenceEquals(
                        variant,
                        selectedVariant));
            }
        }

        private SkinVariant FindVariant(string skinId)
        {
            if (_variants == null)
            {
                return null;
            }

            foreach (SkinVariant variant in _variants)
            {
                if (variant != null &&
                    variant.SkinId == skinId)
                {
                    return variant;
                }
            }

            return null;
        }

        private void OnDestroy()
        {
            _skinService = null;
        }
    }
}