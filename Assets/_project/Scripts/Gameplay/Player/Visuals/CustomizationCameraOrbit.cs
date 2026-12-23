using UnityEngine;
using UnityEngine.EventSystems;

namespace WestRicochet.Gameplay.Player.Visuals
{
    public sealed class CustomizationCameraOrbit : MonoBehaviour, IDragHandler
    {
        [Header("Orbit")]
        [SerializeField] private Transform _orbitRoot;

        [Header("Limits")]
        [SerializeField] private float _minYaw = -45f;
        [SerializeField] private float _maxYaw = 45f;

        [Header("Input")]
        [SerializeField] private float _degreesPerPixel = 0.2f;

        [Header("Smoothing")]
        [SerializeField, Min(0f)]
        private float _smoothTime = 0.08f;

        private Quaternion _initialRootRotation;

        private float _currentYaw;
        private float _targetYaw;
        private float _yawVelocity;

        private bool _isInitialized;

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
            ResetOrbit();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null || _orbitRoot == null)
            {
                return;
            }

            float yawDelta = -eventData.delta.x * _degreesPerPixel;

            _targetYaw = Mathf.Clamp(
                _targetYaw + yawDelta,
                _minYaw,
                _maxYaw);
        }

        private void LateUpdate()
        {
            if (_isInitialized == false)
            {
                return;
            }

            if (_smoothTime <= 0f)
            {
                _currentYaw = _targetYaw;
                _yawVelocity = 0f;
            }
            else
            {
                _currentYaw = Mathf.SmoothDampAngle(
                    _currentYaw,
                    _targetYaw,
                    ref _yawVelocity,
                    _smoothTime,
                    Mathf.Infinity,
                    Time.unscaledDeltaTime);
            }

            ApplyRotation();
        }

        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            if (_orbitRoot == null)
            {
                Debug.LogError(
                    "CustomizationCameraOrbit: OrbitRoot is not assigned.",
                    this);

                enabled = false;
                return;
            }

            _initialRootRotation = _orbitRoot.localRotation;
            _isInitialized = true;
        }

        private void ResetOrbit()
        {
            if (_isInitialized == false)
            {
                return;
            }

            _currentYaw = 0f;
            _targetYaw = 0f;
            _yawVelocity = 0f;

            ApplyRotation();
        }

        private void ApplyRotation()
        {
            _orbitRoot.localRotation =
                _initialRootRotation *
                Quaternion.Euler(
                    0f,
                    _currentYaw,
                    0f);
        }
    }
}