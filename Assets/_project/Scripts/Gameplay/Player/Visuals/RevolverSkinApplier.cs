using System;
using UnityEngine;
using WestRicochet.Meta.Customization;

namespace WestRicochet.Gameplay.Player.Visuals
{
    public sealed class RevolverSkinApplier : MonoBehaviour
    {
        [SerializeField] private Renderer[] _revolverRenderers;

        private RevolverSkinService _skinService;
        private int[] _expectedMaterialCounts;

        private void Awake()
        {
            CacheMaterialCounts();
        }

        public void Bind(RevolverSkinService skinService)
        {
            _skinService = skinService ??
                throw new ArgumentNullException(
                    nameof(skinService));

            ApplySelected();
        }

        public void ApplySelected()
        {
            ApplyPreview(
                _skinService?.GetSelectedSkin());
        }

        public void ApplyPreview(RevolverSkinDefinition skin)
        {
            if (skin == null ||
                skin.Materials == null ||
                skin.Materials.Length == 0)
            {
                return;
            }

            if (_expectedMaterialCounts == null)
            {
                CacheMaterialCounts();
            }

            for (int i = 0; i < _revolverRenderers.Length; i++)
            {
                Renderer target = _revolverRenderers[i];

                if (target == null)
                {
                    continue;
                }

                int expectedCount =
                    _expectedMaterialCounts[i];

                if (expectedCount != skin.Materials.Length)
                {
                    Debug.LogError(
                        $"RevolverSkinApplier: skin '{skin.Id}' has " +
                        $"{skin.Materials.Length} materials, but " +
                        $"'{target.name}' requires {expectedCount}.",
                        this);

                    continue;
                }

                target.sharedMaterials = skin.Materials;
            }
        }

        private void CacheMaterialCounts()
        {
            if (_revolverRenderers == null)
            {
                _revolverRenderers = Array.Empty<Renderer>();
            }

            _expectedMaterialCounts =
                new int[_revolverRenderers.Length];

            for (int i = 0; i < _revolverRenderers.Length; i++)
            {
                Renderer target = _revolverRenderers[i];

                _expectedMaterialCounts[i] =
                    target != null
                        ? target.sharedMaterials.Length
                        : 0;
            }
        }

        private void OnDestroy()
        {
            _skinService = null;
        }
    }
}