using System;
using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WestRicochet.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class FinalRewardWheelView : MonoBehaviour
    {
        private const float FullCircleDegrees = 360f;
        private const float TopDirectionDegrees = 90f;
        private const float Half = 0.5f;

        private static readonly Vector2 Center = new(Half, Half);

        [SerializeField] private FinalRewardWheelSettings _settings;
        [SerializeField] private Sprite _circleSprite;

        private RectTransform _generatedContent;

        private RectTransform Wheel => (RectTransform)transform;

        public bool Build(IReadOnlyList<FinalRewardViewData> segments)
        {
            ClearGeneratedContent();

            if (_settings == null)
            {
                Debug.LogError("Final reward wheel settings are missing.", this);

                return false;
            }

            if (segments == null || segments.Count == 0)
            {
                return false;
            }

            if (_circleSprite == null)
            {
                Debug.LogError("Circle sprite is missing.", this);

                return false;
            }

            _generatedContent = CreateRect("GeneratedContent", Wheel);

            Stretch(_generatedContent);
            CreateWheelBackground();

            float segmentAngle = FullCircleDegrees / segments.Count;

            for (int i = 0; i < segments.Count; i++)
            {
                CreateSegment(
                    segments,
                    i,
                    segmentAngle);
            }

            CreateRewardLabels(segments);

            return true;
        }

        public void ResetRotation()
        {
            Wheel.localRotation = Quaternion.identity;
        }

        public Tween Spin(
            int selectedIndex,
            int segmentCount,
            Action segmentPassed)
        {
            float segmentAngle = FullCircleDegrees / Mathf.Max(1, segmentCount);
            float targetAngle = _settings.FullTurns * FullCircleDegrees - selectedIndex * segmentAngle;
            float previousRotation = Wheel.localEulerAngles.z;

            float travelledAngle = 0f;
            int lastSegmentStep = 0;

            return Wheel.DOLocalRotate(
                    new Vector3(
                        0f,
                        0f,
                        -targetAngle),
                    _settings.SpinDuration,
                    RotateMode.FastBeyond360)
                .SetEase(_settings.SpinEase)
                .SetUpdate(true)
                .OnUpdate(() =>
                {
                    float currentRotation =  Wheel.localEulerAngles.z;

                    travelledAngle += Mathf.Abs(
                        Mathf.DeltaAngle(
                            previousRotation,
                            currentRotation));

                    previousRotation = currentRotation;

                    int segmentStep = Mathf.FloorToInt(
                        (travelledAngle + segmentAngle * 0.5f) /
                        segmentAngle);

                    if (segmentStep <= lastSegmentStep)
                    {
                        return;
                    }

                    lastSegmentStep = segmentStep;
                    segmentPassed?.Invoke();
                });
        }

        private void ClearGeneratedContent()
        {
            if (_generatedContent == null)
            {
                return;
            }

            RectTransform previousContent = _generatedContent;

            _generatedContent = null;

            previousContent.gameObject.SetActive(false);
            Destroy(previousContent.gameObject);
        }

        private void CreateSegment(
            IReadOnlyList<FinalRewardViewData> segments,
            int index,
            float segmentAngle)
        {
            RectTransform segmentRect = CreateRect($"Segment_{index}", _generatedContent);

            Stretch(segmentRect);

            Image image = segmentRect.gameObject.AddComponent<Image>();

            image.sprite = _circleSprite;
            image.color = segments[index].Color;
            image.raycastTarget = false;

            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;

            float gapAngle = segments.Count > 1 ? _settings.SegmentGapAngle : 0f;
            float fillAngle = Mathf.Max(0f, segmentAngle - gapAngle);
            image.fillAmount = fillAngle / FullCircleDegrees;

            float rotation = segmentAngle * Half - index * segmentAngle;

            segmentRect.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    rotation);
        }

        private void CreateRewardLabels(IReadOnlyList<FinalRewardViewData> segments)
        {
            float diameter = Mathf.Min(
                Wheel.rect.width,
                Wheel.rect.height);

            if (diameter <= 0f)
            {
                diameter = _settings.FallbackWheelDiameter;
            }

            float labelRadius = diameter * _settings.LabelRadiusRatio;

            float segmentAngle = FullCircleDegrees / segments.Count;

            for (int i = 0; i < segments.Count; i++)
            {
                float angleDegrees = TopDirectionDegrees - i * segmentAngle;
                float angle = angleDegrees * Mathf.Deg2Rad;

                Vector2 position = new(
                    Mathf.Cos(angle) * labelRadius,
                    Mathf.Sin(angle) * labelRadius);

                RectTransform labelContainer = CreateRect($"Reward_{i}", _generatedContent);

                labelContainer.pivot = Center;
                labelContainer.anchoredPosition = position;

                labelContainer.sizeDelta = new Vector2(
                    diameter * _settings.LabelWidthRatio,
                    _settings.RewardFontSize * _settings.LabelHeightRatio);

                float normalizedAngle = Mathf.Repeat(angleDegrees, FullCircleDegrees);

                float textRotation = normalizedAngle;

                bool isUpsideDown =
                    normalizedAngle > TopDirectionDegrees &&
                    normalizedAngle < FullCircleDegrees - TopDirectionDegrees;

                if (isUpsideDown)
                {
                    textRotation += FullCircleDegrees * Half;
                }

                labelContainer.localRotation =
                    Quaternion.Euler(
                        0f,
                        0f,
                        textRotation);

                TMP_Text label = CreateText(
                    "Value",
                    labelContainer,
                    segments[i].Amount.ToString());

                RectTransform labelRect = label.rectTransform;

                Stretch(labelRect);

                labelRect.pivot = Center;
                labelRect.anchoredPosition = Vector2.zero;
                labelRect.localRotation = Quaternion.identity;

                label.alignment = isUpsideDown ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
                label.enableWordWrapping = false;
            }
        }

        private TMP_Text CreateText(
            string name,
            Transform parent,
            string value)
        {
            RectTransform rect = CreateRect(name, parent);
            Stretch(rect);

            TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();

            if (_settings.RewardFont != null)
            {
                text.font = _settings.RewardFont;
            }

            float minFontSize = Mathf.Min(
                _settings.RewardFontSizeMin,
                _settings.RewardFontSize);

            float maxFontSize = Mathf.Max(
                _settings.RewardFontSizeMin,
                _settings.RewardFontSize);

            text.text = value;

            text.fontStyle = _settings.RewardFontStyle;
            text.color = _settings.RewardTextColor;

            text.enableWordWrapping = false;
            text.margin = Vector4.zero;
            text.raycastTarget = false;

            text.enableAutoSizing = false;
            text.fontSize = maxFontSize;
            text.fontSizeMin = minFontSize;
            text.fontSizeMax = maxFontSize;

            text.enableAutoSizing = true;

            return text;
        }

        private void CreateWheelBackground()
        {
            RectTransform separatorRect = CreateRect("Separator", _generatedContent);

            Stretch(separatorRect);

            Image image = separatorRect.gameObject.AddComponent<Image>();

            image.sprite = _circleSprite;
            image.color = _settings.SeparatorColor;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject instance = new(name, typeof(RectTransform));

            RectTransform rect = (RectTransform)instance.transform;

            rect.SetParent(parent, false);

            rect.anchorMin = Center;
            rect.anchorMax = Center;
            rect.pivot = Center;

            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;

            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}