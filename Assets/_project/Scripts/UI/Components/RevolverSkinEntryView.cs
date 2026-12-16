using System;
using UnityEngine;
using UnityEngine.UI;
using WestRicochet.Infrastructure.Localization;
using WestRicochet.Meta.Customization;

namespace WestRicochet.UI.Components
{
    public sealed class RevolverSkinEntryView : MonoBehaviour
    {
        [SerializeField] private string _skinId;

        [SerializeField] private LocalizedText _title;
        [SerializeField] private Image _icon;

        [SerializeField] private Button _previewButton;
        [SerializeField] private GameObject _previewedMarker;

        [SerializeField] private Button _actionButton;
        [SerializeField] private LocalizedText _actionText;

        public event Action<string> PreviewRequested;
        public event Action<string> ActionRequested;

        public string SkinId => _skinId;

        private void OnEnable()
        {
            _previewButton.onClick.AddListener(OnPreviewClicked);
            _actionButton.onClick.AddListener(OnActionClicked);
        }

        private void OnDisable()
        {
            _previewButton.onClick.RemoveListener(OnPreviewClicked);
            _actionButton.onClick.RemoveListener(OnActionClicked);
        }

        public void SetData(
            RevolverSkinDefinition skin,
            bool isPurchased,
            bool isSelected,
            bool isPreviewed,
            bool canAfford)
        {
            _title.SetKey(skin.LocalizationKey);

            if (_icon != null)
            {
                _icon.sprite = skin.Icon;
                _icon.enabled = skin.Icon != null;
            }

            if (_previewedMarker != null)
            {
                _previewedMarker.SetActive(isPreviewed);
            }

            if (isSelected)
            {
                _actionText.SetKey(LocalizationKeys.SkinSelected);
                _actionButton.interactable = false;
                return;
            }

            if (isPurchased)
            {
                _actionText.SetKey(LocalizationKeys.SkinSelect);
                _actionButton.interactable = true;
                return;
            }

            _actionText.SetKey(
                LocalizationKeys.SkinBuy,
                skin.Price);

            _actionButton.interactable = canAfford;
        }

        private void OnPreviewClicked()
        {
            PreviewRequested?.Invoke(_skinId);
        }

        private void OnActionClicked()
        {
            ActionRequested?.Invoke(_skinId);
        }
    }
}