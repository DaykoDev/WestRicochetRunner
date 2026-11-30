using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WestRicochet.Gameplay.Rewards.Flow
{
    public sealed class FinalBonusRewardWheel : MonoBehaviour
    {
        private const int WheelTextureSize = 512;
        private const float WheelTextureRadius = 248f;
        private const float WheelBorderWidth = 6f;
        private const float SegmentBorderAngle = 1f;

        private static readonly Color BackgroundColor =
            new(0f, 0f, 0f, 0.78f);

        private static readonly Color WheelBorderColor =
            new(0.12f, 0.08f, 0.05f, 1f);

        private static readonly Color PointerColor =
            new(1f, 0.85f, 0.25f, 1f);

        private static readonly Color[] SegmentColors =
        {
            new(0.95f, 0.55f, 0.15f, 1f),
            new(0.15f, 0.55f, 0.9f, 1f),
            new(0.25f, 0.75f, 0.35f, 1f),
            new(0.7f, 0.3f, 0.85f, 1f),
            new(0.95f, 0.3f, 0.25f, 1f),
            new(0.15f, 0.75f, 0.7f, 1f)
        };

        [Header("References")]
        [SerializeField] private RunRewardCollector _rewardCollector;

        [Tooltip("Если не назначен, будет использован первый Canvas в сцене.")]
        [SerializeField] private Canvas _canvas;

        [Header("Rewards")]
        [SerializeField]
        private int[] _rewards =
        {
            10,
            50,
            100
        };

        [Header("Animation")]
        [SerializeField, Min(1)] private int _fullTurns = 5;
        [SerializeField, Min(0.1f)] private float _spinDuration = 4f;
        [SerializeField, Min(0f)] private float _resultDelay = 0.8f;

        [Header("Generated View")]
        [SerializeField, Min(240f)] private float _wheelDiameter = 500f;

        private RectTransform _view;
        private RectTransform _wheel;
        private TMP_Text _resultText;

        private Texture2D _wheelTexture;
        private Sprite _wheelSprite;

        private Sequence _spinSequence;
        private Action _completed;
        private float _previousTimeScale;
        private bool _isPlaying;

        private void Awake()
        {
            BuildView();
        }

        private void OnDestroy()
        {
            Cancel();

            if (_wheelSprite != null)
            {
                Destroy(_wheelSprite);
            }

            if (_wheelTexture != null)
            {
                Destroy(_wheelTexture);
            }
        }

        public void Play(Action completed)
        {
            if (_isPlaying)
            {
                return;
            }

            if (IsConfigured() == false)
            {
                Debug.LogError(
                    "Final bonus reward wheel is not configured.",
                    this);

                // Не блокируем завершение уровня при ошибке настройки.
                completed?.Invoke();
                return;
            }

            int selectedIndex = UnityEngine.Random.Range(
                0,
                _rewards.Length);

            int selectedReward = Mathf.Max(
                0,
                _rewards[selectedIndex]);

            _completed = completed;
            _isPlaying = true;

            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            _view.SetAsLastSibling();
            _view.gameObject.SetActive(true);

            _resultText.text = string.Empty;
            _wheel.localRotation = Quaternion.identity;

            float segmentAngle =
                360f / _rewards.Length;

            float targetAngle =
                _fullTurns * 360f +
                selectedIndex * segmentAngle;

            _spinSequence = DOTween.Sequence()
                .SetUpdate(true);

            _spinSequence.Append(
                _wheel.DOLocalRotate(
                        new Vector3(
                            0f,
                            0f,
                            targetAngle),
                        _spinDuration,
                        RotateMode.FastBeyond360)
                    .SetEase(Ease.OutQuart));

            _spinSequence.AppendCallback(() =>
            {
                _resultText.text = $"+{selectedReward}";
            });

            _spinSequence.AppendInterval(_resultDelay);

            _spinSequence.OnComplete(() =>
            {
                Finish(selectedReward);
            });
        }

        public void Cancel()
        {
            if (_isPlaying == false)
            {
                return;
            }

            _spinSequence?.Kill();
            _spinSequence = null;

            _isPlaying = false;
            _completed = null;

            if (_view != null)
            {
                _view.gameObject.SetActive(false);
            }

            RestoreTimeScale();
        }

        private void BuildView()
        {
            if (_rewards == null ||
                _rewards.Length == 0)
            {
                Debug.LogError(
                    "Final bonus wheel rewards are empty.",
                    this);

                return;
            }

            Canvas canvas = _canvas;

            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }

            if (canvas == null)
            {
                Debug.LogError(
                    "Cannot create final bonus wheel: " +
                    "no Canvas found in the scene.",
                    this);

                return;
            }

            _canvas = canvas;

            _view = CreateRect(
                "FinalRewardWheelView",
                canvas.transform);

            _view.anchorMin = Vector2.zero;
            _view.anchorMax = Vector2.one;
            _view.offsetMin = Vector2.zero;
            _view.offsetMax = Vector2.zero;

            Image background =
                _view.gameObject.AddComponent<Image>();

            background.color = BackgroundColor;
            background.raycastTarget = true;

            CreateWheel();
            CreatePointer();
            CreateResultText();

            _view.gameObject.SetActive(false);
        }

        private void CreateWheel()
        {
            _wheel = CreateRect(
                "Wheel",
                _view);

            _wheel.sizeDelta = new Vector2(
                _wheelDiameter,
                _wheelDiameter);

            Image wheelImage =
                _wheel.gameObject.AddComponent<Image>();

            _wheelTexture = CreateWheelTexture(
                _rewards.Length);

            _wheelSprite = Sprite.Create(
                _wheelTexture,
                new Rect(
                    0f,
                    0f,
                    WheelTextureSize,
                    WheelTextureSize),
                new Vector2(0.5f, 0.5f));

            wheelImage.sprite = _wheelSprite;
            wheelImage.preserveAspect = true;
            wheelImage.raycastTarget = false;

            CreateRewardLabels();
        }

        private void CreateRewardLabels()
        {
            float segmentAngle =
                360f / _rewards.Length;

            float labelRadius =
                _wheelDiameter * 0.31f;

            for (int i = 0; i < _rewards.Length; i++)
            {
                float angle =
                    (90f - i * segmentAngle) *
                    Mathf.Deg2Rad;

                Vector2 position = new(
                    Mathf.Cos(angle) * labelRadius,
                    Mathf.Sin(angle) * labelRadius);

                TMP_Text label = CreateText(
                    $"Reward_{i}",
                    _wheel,
                    _rewards[i].ToString(),
                    54,
                    position);

                label.rectTransform.sizeDelta =
                    new Vector2(
                        _wheelDiameter * 0.35f,
                        70f);
            }
        }

        private void CreatePointer()
        {
            TMP_Text pointer = CreateText(
                "Pointer",
                _view,
                "▼",
                64,
                new Vector2(
                    0f,
                    _wheelDiameter * 0.5f + 12f));

            pointer.color = PointerColor;

            pointer.rectTransform.sizeDelta =
                new Vector2(80f, 80f);
        }

        private void CreateResultText()
        {
            _resultText = CreateText(
                "Result",
                _view,
                string.Empty,
                64,
                new Vector2(
                    0f,
                    -_wheelDiameter * 0.5f - 65f));

            _resultText.rectTransform.sizeDelta =
                new Vector2(
                    _wheelDiameter,
                    90f);
        }

        private static Texture2D CreateWheelTexture(
            int rewardCount)
        {
            Texture2D texture = new(
                WheelTextureSize,
                WheelTextureSize,
                TextureFormat.RGBA32,
                false);

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[
                WheelTextureSize * WheelTextureSize];

            float center =
                (WheelTextureSize - 1) * 0.5f;

            float segmentAngle =
                360f / rewardCount;

            for (int y = 0; y < WheelTextureSize; y++)
            {
                for (int x = 0; x < WheelTextureSize; x++)
                {
                    float dx = x - center;
                    float dy = y - center;

                    float distance = Mathf.Sqrt(
                        dx * dx + dy * dy);

                    int pixelIndex =
                        y * WheelTextureSize + x;

                    if (distance > WheelTextureRadius)
                    {
                        pixels[pixelIndex] = Color.clear;
                        continue;
                    }

                    float angle =
                        Mathf.Atan2(dy, dx) *
                        Mathf.Rad2Deg;

                    // Ноль градусов — верхняя точка колеса.
                    // Дальше угол увеличивается по часовой стрелке.
                    float angleFromTop = Mathf.Repeat(
                        90f - angle,
                        360f);

                    // Сектор 0 должен быть центрирован сверху,
                    // а не начинаться от верхней точки.
                    float shiftedAngle = Mathf.Repeat(
                        angleFromTop + segmentAngle * 0.5f,
                        360f);

                    int segmentIndex = Mathf.Min(
                        rewardCount - 1,
                        Mathf.FloorToInt(
                            shiftedAngle / segmentAngle));

                    float distanceFromSegmentCenter =
                        Mathf.Abs(Mathf.DeltaAngle(
                            angleFromTop,
                            segmentIndex * segmentAngle));

                    bool isSegmentBorder =
                        distanceFromSegmentCenter >=
                        segmentAngle * 0.5f -
                        SegmentBorderAngle;

                    bool isOuterBorder =
                        distance >=
                        WheelTextureRadius -
                        WheelBorderWidth;

                    pixels[pixelIndex] =
                        isSegmentBorder || isOuterBorder
                            ? WheelBorderColor
                            : SegmentColors[
                                segmentIndex %
                                SegmentColors.Length];
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return texture;
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent)
        {
            GameObject instance = new(
                name,
                typeof(RectTransform));

            RectTransform rectTransform =
                (RectTransform)instance.transform;

            rectTransform.SetParent(parent, false);

            rectTransform.anchorMin =
                new Vector2(0.5f, 0.5f);

            rectTransform.anchorMax =
                new Vector2(0.5f, 0.5f);

            rectTransform.pivot =
                new Vector2(0.5f, 0.5f);

            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.localScale = Vector3.one;

            return rectTransform;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string value,
            float fontSize,
            Vector2 position)
        {
            GameObject instance = new(
                name,
                typeof(RectTransform),
                typeof(TextMeshProUGUI));

            RectTransform rectTransform =
                (RectTransform)instance.transform;

            rectTransform.SetParent(parent, false);
            rectTransform.anchoredPosition = position;
            rectTransform.localScale = Vector3.one;

            TMP_Text text =
                instance.GetComponent<TMP_Text>();

            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableWordWrapping = false;
            text.raycastTarget = false;

            return text;
        }

        private void Finish(int reward)
        {
            if (_isPlaying == false)
            {
                return;
            }

            _spinSequence = null;
            _isPlaying = false;

            _rewardCollector.GrantFinalBonusReward(reward);

            _view.gameObject.SetActive(false);
            RestoreTimeScale();

            Action completed = _completed;
            _completed = null;

            completed?.Invoke();
        }

        private void RestoreTimeScale()
        {
            Time.timeScale = _previousTimeScale;
        }

        private bool IsConfigured()
        {
            return _rewardCollector != null &&
                _view != null &&
                _wheel != null &&
                _resultText != null &&
                _rewards != null &&
                _rewards.Length > 0;
        }
    }
}