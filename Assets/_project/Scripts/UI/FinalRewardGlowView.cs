using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace WestRicochet.UI
{
    public sealed class FinalRewardGlowView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform _glow;
        [SerializeField] private Image _glowImage;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float _pulseDuration = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _minAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 0.8f;

        private Sequence _sequence;

        private void OnDisable()
        {
            StopGlow();
        }

        public void StartGlow()
        {
            StopGlow();

            if (_glow == null)
            {
                return;
            }

            _glow.localScale = Vector3.one;

            SetAlpha(_minAlpha);

            _sequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo);

            _sequence.Append(
                _glow.DOScale(
                        1.06f,
                        _pulseDuration)
                    .SetEase(Ease.InOutSine));

            if (_glowImage != null)
            {
                _sequence.Join(
                    _glowImage.DOFade(
                        _maxAlpha,
                        _pulseDuration));
            }
        }

        public void StopGlow()
        {
            _sequence?.Kill();
            _sequence = null;

            if (_glow != null)
            {
                _glow.localScale = Vector3.one;
            }

            SetAlpha(_maxAlpha);
        }

        private void SetAlpha(float alpha)
        {
            if (_glowImage == null)
            {
                return;
            }

            Color color = _glowImage.color;
            color.a = alpha;
            _glowImage.color = color;
        }
    }
}