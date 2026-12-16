using System;
using UnityEngine;

namespace WestRicochet.UI.Components
{
    [Serializable]
    public sealed class RectTransformLayoutSettings
    {
        [SerializeField] private Vector2 _anchor;
        [SerializeField] private Vector2 _pivot;
        [SerializeField] private Vector2 _anchoredPosition;

        public void Apply(RectTransform target, Vector2 fixedSize)
        {
            target.anchorMin = _anchor;
            target.anchorMax = _anchor;
            target.pivot = _pivot;

            target.sizeDelta = fixedSize;
            target.anchoredPosition = _anchoredPosition;
        }
    }
}