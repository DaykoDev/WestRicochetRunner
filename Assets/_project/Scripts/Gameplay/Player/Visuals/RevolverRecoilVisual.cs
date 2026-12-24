using DG.Tweening;
using UnityEngine;
using WestRicochet.Gameplay.Balls.Shooting;

namespace WestRicochet.Gameplay.Player.Visuals
{
    public sealed class RevolverRecoilVisual : MonoBehaviour
    {
        [SerializeField] private BallLauncher _ballLauncher;
        [SerializeField] private Transform _recoilRoot;
        [SerializeField, Range(0, 1)] private int _revolverIndex;

        [Header("Recoil")]
        [SerializeField, Min(0f)] private float _recoilDistance = 0.08f;
        [SerializeField, Min(0f)] private float _recoilAngle = 6f;
        [SerializeField, Min(0.01f)] private float _recoilDuration = 0.12f;

        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;

        private void Awake()
        {
            if (_ballLauncher == null)
            {
                Debug.LogError("BallLauncher is not assigned.", this);
            }

            if (_recoilRoot == null)
            {
                Debug.LogError("Recoil root is not assigned.", this);
            }

            _initialLocalPosition = _recoilRoot.localPosition;
            _initialLocalRotation = _recoilRoot.localRotation;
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

            ResetRecoil();
        }

        private void OnFired(int revolverIndex)
        {
            if (revolverIndex != _revolverIndex || _recoilRoot == null)
            {
                return;
            }

            _recoilRoot.DOKill(true);

            _recoilRoot.DOPunchPosition(Vector3.back * _recoilDistance, _recoilDuration, 1, 0f);

            _recoilRoot.DOPunchRotation(Vector3.left * _recoilAngle, _recoilDuration, 1, 0f);
        }

        private void ResetRecoil()
        {
            if (_recoilRoot == null)
            {
                return;
            }

            _recoilRoot.DOKill();

            _recoilRoot.localPosition = _initialLocalPosition;
            _recoilRoot.localRotation = _initialLocalRotation;
        }
    }
}