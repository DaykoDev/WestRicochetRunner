using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WestRicochet.UI
{
    public sealed class FinalRewardResultView : MonoBehaviour
    {
        [Header("Result")]
        [SerializeField] private TMP_Text _resultText;

        [Header("Actions")]
        [SerializeField] private GameObject _actionsRoot;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _retryButton;

        [Header("Result Animation")]
        [SerializeField, Min(0f)] private float _initialScale = 0.6f;
        [SerializeField, Min(0f)] private float _showDuration = 0.35f;
        [SerializeField] private Ease _showEase = Ease.OutBack;

        private Tween _resultTween;

        public event Action ContinueRequested;
        public event Action RetryRequested;

        public bool IsConfigured =>
            _resultText != null &&
            _continueButton != null &&
            _retryButton != null;

        private void OnEnable()
        {
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (_retryButton != null)
            {
                _retryButton.onClick.AddListener(OnRetryClicked);
            }
        }

        private void OnDisable()
        {
            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            }

            if (_retryButton != null)
            {
                _retryButton.onClick.RemoveListener(OnRetryClicked);
            }

            StopAnimations();
        }

        public void Clear()
        {
            StopAnimations();

            _resultText.text = string.Empty;
            HideActions();
        }

        public void Show(int totalReward)
        {
            _resultText.text = $"+{Mathf.Max(0, totalReward)}";

            _resultTween?.Kill();

            _resultText.rectTransform.localScale = Vector3.one * _initialScale;

            _resultTween = _resultText.rectTransform
                .DOScale(Vector3.one, _showDuration)
                .SetEase(_showEase)
                .SetUpdate(true);
        }

        public void ShowActions(bool canRetry)
        {
            if (_actionsRoot != null)
            {
                _actionsRoot.SetActive(true);
            }

            _continueButton.gameObject.SetActive(true);
            _continueButton.interactable = true;

            _retryButton.gameObject.SetActive(canRetry);
            _retryButton.interactable = canRetry;
        }

        public void HideActions()
        {
            if (_actionsRoot != null)
            {
                _actionsRoot.SetActive(false);
            }

            if (_continueButton != null)
            {
                _continueButton.gameObject.SetActive(false);
            }

            if (_retryButton != null)
            {
                _retryButton.gameObject.SetActive(false);
            }
        }

        public void SetActionsInteractable(bool isInteractable)
        {
            if (_continueButton != null)
            {
                _continueButton.interactable = isInteractable;
            }

            if (_retryButton != null)
            {
                _retryButton.interactable = isInteractable;
            }
        }

        public void StopAnimations()
        {
            _resultTween?.Kill();
            _resultTween = null;
        }

        private void OnContinueClicked()
        {
            ContinueRequested?.Invoke();
        }

        private void OnRetryClicked()
        {
            RetryRequested?.Invoke();
        }
    }
}