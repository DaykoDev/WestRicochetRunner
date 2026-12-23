using DG.Tweening;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Runtime
{
    public sealed class FinishCelebration : MonoBehaviour
    {
        [Header("Effects")]
        [SerializeField] private ParticleSystem[] _fireworks;

        [Header("Sound")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _victoryClip;

        [Header("Finish Line")]
        [SerializeField] private Transform _finishLineVisual;
        [SerializeField, Min(0f)] private float _linePunchDuration = 0.3f;
        [SerializeField, Min(0f)] private float _linePunchScale = 0.08f;

        private Tween _lineTween;
        private Vector3 _initialLineScale;

        private void Awake()
        {
            if (_finishLineVisual != null)
            {
                _initialLineScale = _finishLineVisual.localScale;
            }
        }

        public void Play()
        {
            PlayVictorySound();
            PlayFireworks();
            PunchFinishLine();
        }

        private void PlayVictorySound()
        {
            if (_audioSource == null || _victoryClip == null)
            {
                return;
            }

            _audioSource.PlayOneShot(_victoryClip);
        }

        private void PlayFireworks()
        {
            if (_fireworks == null)
            {
                return;
            }

            foreach (ParticleSystem effect in _fireworks)
            {
                if (effect == null)
                {
                    continue;
                }

                effect.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmittingAndClear);

                effect.Play(true);
            }
        }

        private void PunchFinishLine()
        {
            if (_finishLineVisual == null)
            {
                return;
            }

            _lineTween?.Kill();
            _finishLineVisual.localScale = _initialLineScale;

            _lineTween = _finishLineVisual
                .DOPunchScale(
                    Vector3.one * _linePunchScale,
                    _linePunchDuration,
                    1,
                    0f)
                .OnComplete(() =>
                {
                    _finishLineVisual.localScale = _initialLineScale;
                    _lineTween = null;
                });
        }

        private void OnDisable()
        {
            _lineTween?.Kill();
            _lineTween = null;

            if (_finishLineVisual != null)
            {
                _finishLineVisual.localScale = _initialLineScale;
            }
        }
    }
}