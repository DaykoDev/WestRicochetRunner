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

        [SerializeField] private Button _actionButton;
        [SerializeField] private LocalizedText _actionText;

        public event Action<string> ActionRequested;

        public string SkinId => _skinId;

        private void OnEnable()
        {
            _actionButton.onClick.AddListener(OnActionClicked);
        }

        private void OnDisable()
        {
            _actionButton.onClick.RemoveListener(OnActionClicked);
        }

        public void SetData(
            RevolverSkinDefinition skin,
            bool isPurchased,
            bool isSelected,
            bool canAfford)
        {
            _title.SetKey(skin.LocalizationKey);

            if (_icon != null)
            {
                _icon.sprite = skin.Icon;
                _icon.enabled = skin.Icon != null;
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

        private void OnActionClicked()
        {
            ActionRequested?.Invoke(_skinId);
        }
    }
}