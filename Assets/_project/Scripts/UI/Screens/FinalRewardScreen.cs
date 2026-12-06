using DG.Tweening;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WestRicochet.UI.Screens
{
    public sealed class FinalRewardScreen : MonoBehaviour
    {
        private enum ScreenState
        {
            Hidden,
            WaitingForSpin,
            Spinning,
            ShowingResult
        }

        [Header("References")]
        [SerializeField] private FinalRewardWheelView _wheel;
        [SerializeField] private Button _spinButton;
        [SerializeField] private TMP_Text _resultText;

        [Header("Spin")]
        [SerializeField, Min(0f)] private float _resultDelay = 1f;

        [Header("Glow")]
        [SerializeField] private RectTransform _glow;
        [SerializeField] private Image _glowImage;
        [SerializeField, Min(0.1f)] private float _glowPulseDuration = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _glowMinAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _glowMaxAlpha = 0.8f;

        private IReadOnlyList<FinalRewardViewData> _rewards;

        private Sequence _spinSequence;
        private Sequence _glowSequence;
        private Tween _resultTween;

        private ScreenState _state = ScreenState.Hidden;

        public event Action Shown;
        public event Action SpinRequested;
        public event Action SpinStarted;
        public event Action SpinTick;
        public event Action SpinStopped;
        public event Action ResultShown;
        public event Action Hidden;
        public event Action AnimationCompleted;

        private void OnEnable()
        {
            if (_spinButton != null)
            {
                _spinButton.onClick.AddListener(OnSpinClicked);
            }
        }

        private void OnDisable()
        {
            if (_spinButton != null)
            {
                _spinButton.onClick.RemoveListener(OnSpinClicked);
            }

            StopAnimations();
            _state = ScreenState.Hidden;
        }

        public bool Show(IReadOnlyList<FinalRewardViewData> rewards)
        {
            StopAnimations();

            _rewards = rewards;

            if (IsConfigured() == false || _wheel.Build(_rewards) == false)
            {
                Debug.LogError("Final reward screen is not configured.", this);

                return false;
            }

            gameObject.SetActive(true);

            _state = ScreenState.WaitingForSpin;

            _wheel.ResetRotation();
            _resultText.text = string.Empty;

            _spinButton.gameObject.SetActive(true);
            _spinButton.interactable = true;

            StartGlow();

            Shown?.Invoke();

            return true;
        }

        public void Hide()
        {
            StopAnimations();

            _state = ScreenState.Hidden;
            _rewards = null;

            Hidden?.Invoke();

            gameObject.SetActive(false);
        }
        public void Spin(int selectedIndex)
        {
            if (_state != ScreenState.WaitingForSpin)
            {
                return;
            }

            if (selectedIndex < 0 || selectedIndex >= _rewards.Count)
            {
                Debug.LogError("Invalid final reward index.", this);

                return;
            }

            int reward = Mathf.Max(0, _rewards[selectedIndex].Amount);

            StartSpin(selectedIndex, reward);
        }

        private void OnSpinClicked()
        {
            if (_state != ScreenState.WaitingForSpin)
            {
                return;
            }

            SpinRequested?.Invoke();
        }

        private void StartSpin( int selectedIndex, int selectedReward)
        {
            _state = ScreenState.Spinning;

            _spinButton.interactable = false;
            _spinButton.gameObject.SetActive(false);

            SpinStarted?.Invoke();

            _spinSequence = DOTween.Sequence().SetUpdate(true);

            _spinSequence.Append(
                _wheel.Spin(
                    selectedIndex,
                     _rewards.Count,
                    () => SpinTick?.Invoke()));

            _spinSequence.AppendCallback(() =>
            {
                _state = ScreenState.ShowingResult;
                SpinStopped?.Invoke();
                ShowResult(selectedReward);
            });

            _spinSequence.AppendInterval(_resultDelay);

            _spinSequence.OnComplete(() =>
            {
                Finish();
            });
        }

        private void ShowResult(int reward)
        {
            StopGlow();

            _resultText.text = $"+{reward}";

            _resultTween?.Kill();

            _resultText.rectTransform.localScale =
                Vector3.one * 0.6f;

            _resultTween = _resultText.rectTransform
                .DOScale(1f, 0.35f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);

            ResultShown?.Invoke();
        }

        private void Finish()
        {
            if (_state != ScreenState.ShowingResult)
            {
                return;
            }

            _spinSequence = null;
            _state = ScreenState.Hidden;

            AnimationCompleted?.Invoke();
        }

        private void StartGlow()
        {
            StopGlow();

            if (_glow == null)
            {
                return;
            }

            _glow.localScale = Vector3.one;

            SetGlowAlpha(_glowMinAlpha);

            _glowSequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo);

            _glowSequence.Append(
                _glow.DOScale(
                        1.06f,
                        _glowPulseDuration)
                    .SetEase(Ease.InOutSine));

            if (_glowImage != null)
            {
                _glowSequence.Join(
                    _glowImage.DOFade(
                        _glowMaxAlpha,
                        _glowPulseDuration));
            }
        }

        private void SetGlowAlpha(float alpha)
        {
            if (_glowImage == null)
            {
                return;
            }

            Color color = _glowImage.color;
            color.a = alpha;
            _glowImage.color = color;
        }

        private void StopGlow()
        {
            _glowSequence?.Kill();
            _glowSequence = null;

            if (_glow != null)
            {
                _glow.localScale = Vector3.one;
            }

            SetGlowAlpha(_glowMaxAlpha);
        }

        private void StopAnimations()
        {
            _spinSequence?.Kill();
            _spinSequence = null;

            StopGlow();

            _resultTween?.Kill();
            _resultTween = null;
        }

        private bool IsConfigured()
        {
            return _wheel != null &&
                _spinButton != null &&
                _resultText != null &&
                _rewards != null &&
                _rewards.Count > 0;
        }
    }
}