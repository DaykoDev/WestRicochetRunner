using UnityEngine;
using WestRicochet.UI.Screens;

namespace WestRicochet.UI
{
    public sealed class FinalRewardEffects : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FinalRewardScreen _screen;

        [Header("Audio")]
        [SerializeField] private AudioSource _shownAudio;
        [SerializeField] private AudioSource _spinStoppedAudio;
        [SerializeField] private AudioSource _resultAudio;

        [Header("Particles")]
        [SerializeField] private ParticleSystem _idleParticles;

        [SerializeField] private ParticleSystem _spinStoppedParticles;

        [SerializeField] private ParticleSystem _resultParticles;

        [Header("Spin Sound")]
        [SerializeField] private AudioSource _segmentTickAudio;

        [SerializeField, Range(0f, 1f)] private float _segmentTickVolume = 0.45f;

        [SerializeField] private Vector2 _segmentTickPitchRange = new(0.97f, 1.03f);

        private void Awake()
        {
            ConfigureParticles(_idleParticles);
            ConfigureParticles(_spinStoppedParticles);
            ConfigureParticles(_resultParticles);
        }

        private void OnEnable()
        {
            if (_screen == null)
            {
                return;
            }

            _screen.Opened += OnShown;
            _screen.SpinStarted += OnSpinStarted;
            _screen.SpinTicked += OnSpinTick;
            _screen.SpinStopped += OnSpinStopped;
            _screen.ResultShown += OnResultShown;
            _screen.Closed += OnHidden;
        }

        private void OnDisable()
        {
            if (_screen != null)
            {
                _screen.Opened -= OnShown;
                _screen.SpinStarted -= OnSpinStarted;
                _screen.SpinTicked -= OnSpinTick;
                _screen.SpinStopped -= OnSpinStopped;
                _screen.ResultShown -= OnResultShown;
                _screen.Closed -= OnHidden;
            }

            StopSegmentTicks();
            StopAllParticles();
        }

        private void StopSegmentTicks()
        {
            if (_segmentTickAudio != null)
            {
                _segmentTickAudio.Stop();
            }
        }

        private void StopAllParticles()
        {
            StopParticles(_idleParticles);
            StopParticles(_spinStoppedParticles);
            StopParticles(_resultParticles);
        }

        private static void PlayAudio(AudioSource audio)
        {
            if (audio == null ||
                audio.clip == null)
            {
                return;
            }

            audio.Play();
        }

        private static void ConfigureParticles(ParticleSystem particles)
        {
            if (particles == null)
            {
                return;
            }

            ParticleSystem.MainModule main =
                particles.main;

            main.playOnAwake = false;
            main.useUnscaledTime = true;
        }

        private static void RestartParticles(ParticleSystem particles)
        {
            if (particles == null)
            {
                return;
            }

            particles.Stop(
                true,
                ParticleSystemStopBehavior
                    .StopEmittingAndClear);

            particles.Play(true);
        }

        private static void StopParticles(ParticleSystem particles)
        {
            if (particles == null)
            {
                return;
            }

            particles.Stop(
                true,
                ParticleSystemStopBehavior
                    .StopEmittingAndClear);
        }

        private void OnShown()
        {
            PlayAudio(_shownAudio);
            RestartParticles(_idleParticles);
        }

        private void OnSpinStarted()
        {
            StopParticles(_idleParticles);
        }

        private void OnSpinTick()
        {
            if (_segmentTickAudio == null ||
                _segmentTickAudio.clip == null)
            {
                return;
            }

            _segmentTickAudio.pitch = Random.Range(
                _segmentTickPitchRange.x,
                _segmentTickPitchRange.y);

            _segmentTickAudio.PlayOneShot(
                _segmentTickAudio.clip,
                _segmentTickVolume);
        }

        private void OnSpinStopped()
        {
            StopSegmentTicks();

            PlayAudio(_spinStoppedAudio);
            RestartParticles(_spinStoppedParticles);
        }

        private void OnResultShown()
        {
            PlayAudio(_resultAudio);
            RestartParticles(_resultParticles);
        }

        private void OnHidden()
        {
            StopSegmentTicks();
            StopAllParticles();
        }
    }
}