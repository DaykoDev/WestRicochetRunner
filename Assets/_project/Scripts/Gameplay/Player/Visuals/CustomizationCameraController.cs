using Cinemachine;
using UnityEngine;

namespace WestRicochet.Gameplay.Player.Visuals
{
    public sealed class CustomizationCameraController : MonoBehaviour
    {
        [Header("Customization Cameras")]
        [SerializeField] private CinemachineVirtualCamera _defaultCamera;
        [SerializeField] private CinemachineVirtualCamera _portraitCamera;

        [Header("Priorities")]
        [SerializeField] private int _activePriority = 30;
        [SerializeField] private int _inactivePriority;

        private bool _isPreviewing;
        private bool? _isPortrait;

        private void Awake()
        {
            if (_defaultCamera == null ||
                _portraitCamera == null)
            {
                Debug.LogError(
                    "CustomizationCameraController: " +
                    "Assign both customization cameras.",
                    this);

                enabled = false;
                return;
            }

            _defaultCamera.gameObject.SetActive(true);
            _portraitCamera.gameObject.SetActive(true);

            Restore();
        }

        private void LateUpdate()
        {
            if (_isPreviewing == false)
            {
                return;
            }

            bool isPortrait = Screen.height > Screen.width;

            if (_isPortrait == isPortrait)
            {
                return;
            }

            ApplyCameraPriorities(isPortrait);
        }

        public void ShowPreview()
        {
            _isPreviewing = true;

            ApplyCameraPriorities(Screen.height > Screen.width);
        }

        public void Restore()
        {
            _isPreviewing = false;
            _isPortrait = null;

            SetPriority(_defaultCamera, _inactivePriority);
            SetPriority(_portraitCamera, _inactivePriority);
        }

        private void ApplyCameraPriorities(bool isPortrait)
        {
            _isPortrait = isPortrait;

            int defaultPriority =
                _isPreviewing && isPortrait == false
                    ? _activePriority
                    : _inactivePriority;

            int portraitPriority =
                _isPreviewing && isPortrait
                    ? _activePriority
                    : _inactivePriority;

            SetPriority(_defaultCamera, defaultPriority);
            SetPriority(_portraitCamera, portraitPriority);
        }

        private static void SetPriority(CinemachineVirtualCamera targetCamera, int priority)
        {
            if (targetCamera != null)
            {
                targetCamera.Priority = priority;
            }
        }
    }
}