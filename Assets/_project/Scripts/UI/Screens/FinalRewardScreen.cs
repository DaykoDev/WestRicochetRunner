using DG.Tweening;
using System;
using System.Collections.Generic;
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
            ShowingResult,
            WaitingForAd
        }

        [Header("References")]
        [SerializeField] private FinalRewardWheelView _wheel;
        [SerializeField] private FinalRewardResultView _resultView;
        [SerializeField] private FinalRewardGlowView _glowView;
        [SerializeField] private Button _spinButton;

        [Header("Spin")]
        [SerializeField, Min(0f)] private float _resultDelay = 1f;

        private IReadOnlyList<FinalRewardViewData> _rewards;
        private Sequence _spinSequence;

        private ScreenState _state = ScreenState.Hidden;

        public event Action Opened;
        public event Action SpinRequested;
        public event Action SpinStarted;
        public event Action SpinTicked;
        public event Action SpinStopped;
        public event Action ResultShown;
        public event Action Closed;
        public event Action AnimationCompleted;

        public event Action ContinueRequested;
        public event Action RetryRequested;

        private void OnEnable()
        {
            if (_spinButton != null)
            {
                _spinButton.onClick.AddListener(OnSpinClicked);
            }

            if (_resultView != null)
            {
                _resultView.ContinueRequested += OnContinueRequested;
                _resultView.RetryRequested += OnRetryRequested;
            }
        }

        private void OnDisable()
        {
            if (_spinButton != null)
            {
                _spinButton.onClick.RemoveListener(OnSpinClicked);
            }

            if (_resultView != null)
            {
                _resultView.ContinueRequested -= OnContinueRequested;
                _resultView.RetryRequested -= OnRetryRequested;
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
            _resultView.Clear();

            _spinButton.gameObject.SetActive(true);
            _spinButton.interactable = true;

            _glowView.StartGlow();

            Opened?.Invoke();

            return true;
        }

        public void Hide()
        {
            StopAnimations();

            _state = ScreenState.Hidden;
            _rewards = null;

            if (_resultView != null)
            {
                _resultView.HideActions();
            }

            Closed?.Invoke();

            gameObject.SetActive(false);
        }
        public void Spin(int selectedIndex, int displayedTotalReward)
        {
            if (_state != ScreenState.WaitingForSpin)
            {
                return;
            }

            if (IsValidRewardIndex(selectedIndex) == false)
            {
                Debug.LogError("Invalid final reward index.", this);

                return;
            }

            StartSpin(selectedIndex, displayedTotalReward);
        }

        public void SpinAgain(int selectedIndex, int displayedTotalReward)
        {
            if (_state != ScreenState.ShowingResult &&
                _state != ScreenState.WaitingForAd)
            {
                return;
            }

            if (IsValidRewardIndex(selectedIndex) == false)
            {
                Debug.LogError("Invalid final reward index.", this);

                return;
            }

            _resultView.Clear();

            _state = ScreenState.WaitingForSpin;

            _glowView.StartGlow();

            Spin(selectedIndex, displayedTotalReward);
        }

        public void ShowResultActions(bool canRetry)
        {
            if (_state != ScreenState.ShowingResult &&
                _state != ScreenState.WaitingForAd)
            {
                return;
            }

            _state = ScreenState.ShowingResult;

            _resultView.ShowActions(canRetry);
        }

        private void OnSpinClicked()
        {
            if (_state != ScreenState.WaitingForSpin)
            {
                return;
            }

            SpinRequested?.Invoke();
        }

        private void OnContinueRequested()
        {
            if (_state != ScreenState.ShowingResult)
            {
                return;
            }

            _resultView.SetActionsInteractable(false);

            ContinueRequested?.Invoke();
        }

        private void OnRetryRequested()
        {
            if (_state != ScreenState.ShowingResult)
            {
                return;
            }

            _state = ScreenState.WaitingForAd;

            _resultView.SetActionsInteractable(false);

            RetryRequested?.Invoke();
        }

        private void StartSpin(int selectedIndex, int displayedTotalReward)
        {
            _state = ScreenState.Spinning;

            _spinButton.interactable = false;
            _spinButton.gameObject.SetActive(false);

            _resultView.HideActions();

            SpinStarted?.Invoke();

            _spinSequence = DOTween.Sequence().SetUpdate(true);

            _spinSequence.Append(
                _wheel.Spin(
                    selectedIndex,
                    _rewards.Count,
                    () => SpinTicked?.Invoke()));

            _spinSequence.AppendCallback(() =>
            {
                _state = ScreenState.ShowingResult;

                SpinStopped?.Invoke();

                ShowResult(displayedTotalReward);
            });

            _spinSequence.AppendInterval(_resultDelay);
            _spinSequence.OnComplete(FinishSpin);
        }

        private void ShowResult(int displayedTotalReward)
        {
            _glowView.StopGlow();
            _resultView.Show(displayedTotalReward);

            ResultShown?.Invoke();
        }

        private void FinishSpin()
        {
            if (_state != ScreenState.ShowingResult)
            {
                return;
            }

            _spinSequence = null;

            AnimationCompleted?.Invoke();
        }

        private bool IsValidRewardIndex(int selectedIndex)
        {
            return _rewards != null &&
                   selectedIndex >= 0 &&
                   selectedIndex < _rewards.Count;
        }

        private void StopAnimations()
        {
            _spinSequence?.Kill();
            _spinSequence = null;

            if (_glowView != null)
            {
                _glowView.StopGlow();
            }

            if (_resultView != null)
            {
                _resultView.StopAnimations();
            }
        }

        private bool IsConfigured()
        {
            return _wheel != null &&
                   _resultView != null &&
                   _resultView.IsConfigured &&
                   _glowView != null &&
                   _spinButton != null &&
                   _rewards != null &&
                   _rewards.Count > 0;
        }
    }
}