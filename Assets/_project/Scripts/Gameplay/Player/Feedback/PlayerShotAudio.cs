using UnityEngine;
using WestRicochet.Gameplay.Balls.Shooting;
using WestRicochet.Meta.Customization;

namespace WestRicochet.Gameplay.Player.Feedback
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PlayerShotAudio : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BallLauncher _ballLauncher;

        [Header("Fallback")]
        [SerializeField] private AudioClip[] _fallbackShotClips;

        [Header("Sound")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.7f;

        [SerializeField]
        private Vector2 _pitchRange = new(0.95f, 1.05f);

        private AudioSource _audioSource;
        private RevolverSkinService _skinService;
        private AudioClip[] _activeShotClips;
        private float _activeVolumeMultiplier = 1f;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();

            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.dopplerLevel = 0f;

            _activeShotClips = _fallbackShotClips;
        }

        public void Bind(RevolverSkinService skinService)
        {
            Unbind();

            _skinService = skinService;

            if (_skinService != null)
            {
                _skinService.Changed += OnSelectedSkinChanged;
            }

            OnSelectedSkinChanged();
        }

        private void OnEnable()
        {
            if (_ballLauncher != null)
            {
                _ballLauncher.Fired += OnFired;
            }
        }

        private void OnDisable()
        {
            if (_ballLauncher != null)
            {
                _ballLauncher.Fired -= OnFired;
            }
        }

        private void OnSelectedSkinChanged()
        {
            RevolverSkinDefinition skin = _skinService?.GetSelectedSkin();

            if (skin != null &&
                skin.ShotClips != null &&
                skin.ShotClips.Length > 0)
            {
                _activeShotClips = skin.ShotClips;
                _activeVolumeMultiplier = skin.ShotVolumeMultiplier;

                return;
            }

            _activeShotClips = _fallbackShotClips;
            _activeVolumeMultiplier = 1f;
        }

        private void OnFired(int revolverIndex)
        {
            if (_activeShotClips == null || _activeShotClips.Length == 0)
            {
                return;
            }

            AudioClip clip = _activeShotClips[Random.Range(0, _activeShotClips.Length)];

            if (clip == null)
            {
                return;
            }

            _audioSource.pitch = Random.Range(
                _pitchRange.x,
                _pitchRange.y);

            float volume = Mathf.Clamp01(_volume * _activeVolumeMultiplier);

            _audioSource.PlayOneShot(clip, volume);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_skinService != null)
            {
                _skinService.Changed -= OnSelectedSkinChanged;
                _skinService = null;
            }
        }
    }
}