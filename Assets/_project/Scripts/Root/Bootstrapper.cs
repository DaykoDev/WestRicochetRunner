using DG.Tweening;
using UnityEngine;

namespace WestRicochet.Root
{
    public class Bootstrapper : MonoBehaviour
    {
        private const int TweenersCapacity = 500;
        private const int SequencesCapacity = 250;

        [SerializeField] private SceneReferences _sceneReferences;

        private CompositionRoot _compositionRoot;

        private void Awake()
        {
            DOTween.SetTweensCapacity(
                tweenersCapacity: TweenersCapacity,
                sequencesCapacity: SequencesCapacity);
        }

        private void Start()
        {
            _compositionRoot = new CompositionRoot(_sceneReferences);
            _compositionRoot.Initialize();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _compositionRoot?.FlushSave();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus == false)
            {
                _compositionRoot?.FlushSave();
            }
        }

        private void OnApplicationQuit()
        {
            _compositionRoot?.FlushSave();
        }

        private void OnDestroy()
        {
            _compositionRoot?.Dispose();
        }

#if UNITY_EDITOR
        [ContextMenu("Debug/Reset All Save")]
        private void ResetAllSave()
        {
            if (Application.isPlaying == false || _compositionRoot == null)
            {
                Debug.LogWarning("Сброс доступен в Play Mode после создания CompositionRoot.");

                return;
            }

            _compositionRoot.ResetAllSave();
        }
#endif
    }
}