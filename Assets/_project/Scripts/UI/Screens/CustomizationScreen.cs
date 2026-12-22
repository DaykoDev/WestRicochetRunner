using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WestRicochet.UI.Components;

namespace WestRicochet.UI.Screens
{
    public sealed class CustomizationScreen : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _outsideButton;

        [SerializeField]
        private RevolverSkinEntryView[] _skinViews;

        public event Action Closed;

        public IReadOnlyList<RevolverSkinEntryView> SkinViews => _skinViews;

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseClicked);
            _outsideButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseClicked);
            _outsideButton.onClick.RemoveListener(OnCloseClicked);
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void OnCloseClicked()
        {
            Closed?.Invoke();
        }
    }
}