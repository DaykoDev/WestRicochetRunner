using System;
using UnityEngine;

namespace WestRicochet.UI.Components
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class OrientationPanelAdapter : MonoBehaviour
    {
        [SerializeField]
        private RectTransformLayoutSettings _defaultLayout;

        [SerializeField]
        private RectTransformLayoutSettings _portraitLayout;

        private RectTransform _rectTransform;
        private Vector2 _fixedSize;
        private bool? _isPortrait;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();

            _fixedSize = _rectTransform.rect.size;

            ApplyLayout(Screen.height > Screen.width);
        }

        private void LateUpdate()
        {
            bool isPortrait = Screen.height > Screen.width;

            if (_isPortrait == isPortrait)
            {
                return;
            }

            ApplyLayout(isPortrait);
        }

        private void ApplyLayout(bool isPortrait)
        {
            _isPortrait = isPortrait;

            RectTransformLayoutSettings layout =
                isPortrait
                    ? _portraitLayout
                    : _defaultLayout;

            layout.Apply(_rectTransform, _fixedSize);
        }
    }
}