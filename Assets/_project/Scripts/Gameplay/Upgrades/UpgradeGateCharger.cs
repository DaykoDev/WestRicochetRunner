using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WestRicochet.Gameplay.Balls;
using WestRicochet.Infrastructure.Localization;

namespace WestRicochet.Gameplay.Upgrades
{
    public class UpgradeGateCharger : MonoBehaviour
    {
        [Header("Availability")]
        [SerializeField, Min(1)] private int _minLevel = 1;

        [Header("Upgrade")]
        [SerializeField] private UpgradeType _type = UpgradeType.BallCount;
        [SerializeField, Min(0f)] private float _initialBonus = 2f;
        [SerializeField, Min(0f)] private float _bonusPerBall = 1f;
        [SerializeField, Min(0f)] private float _maxBonus = 15f;

        [Header("Display")]
        [SerializeField] private TMP_Text _bonusText;
        [SerializeField] private LocalizedText _localizedBonusText;

        [Header("Animation")]
        [SerializeField, Min(0f)] private float _countDuration = 0.12f;
        [SerializeField, Min(0f)] private float _punchDuration = 0.18f;
        [SerializeField, Min(0f)] private float _punchScale = 0.25f;

        private readonly Dictionary<Ball, int> _lastChargedLaunches = new();

        private Tween _countTween;
        private Tween _punchTween;

        private Vector3 _initialTextScale;
        private float _displayedBonus;

        public UpgradeType Type => _type;
        public float CurrentBonus { get; private set; }
        public int MinLevel => _minLevel;

        private void Awake()
        {
            CurrentBonus = _type.IsSpecial()
                ? 0f
                : Mathf.Clamp(_initialBonus, 0f, _maxBonus);

            _displayedBonus = CurrentBonus;

            if (_bonusText != null)
            {
                _initialTextScale = _bonusText.transform.localScale;
            }

            UpdateText(CurrentBonus);
        }

        private void OnDisable()
        {
            _countTween?.Kill();
            _punchTween?.Kill();

            _countTween = null;
            _punchTween = null;

            if (_bonusText != null)
            {
                _bonusText.transform.localScale = _initialTextScale;
            }
        }

        public bool TryCharge(Ball ball)
        {
            if (_type.IsSpecial())
            {
                return false;
            }

            if (ball == null || ball.IsActive == false)
            {
                return false;
            }

            if (_lastChargedLaunches.TryGetValue(ball, out int launchId) && launchId == ball.LaunchId)
            {
                return false;
            }

            _lastChargedLaunches[ball] = ball.LaunchId;

            float newBonus = Mathf.Min(_maxBonus, CurrentBonus + _bonusPerBall);

            if (Mathf.Approximately(newBonus, CurrentBonus))
            {
                return false;
            }

            CurrentBonus = newBonus;
            AnimateDisplay();

            return true;
        }

        private void AnimateDisplay()
        {
            if (_bonusText == null)
            {
                _displayedBonus = CurrentBonus;
                return;
            }

            _countTween?.Kill();
            _punchTween?.Kill();

            Transform textTransform = _bonusText.transform;

            textTransform.localScale = _initialTextScale;

            _countTween = DOVirtual.Float(
                    _displayedBonus,
                    CurrentBonus,
                    _countDuration,
                    value =>
                    {
                        _displayedBonus = value;
                        UpdateText(value);
                    })
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    _displayedBonus = CurrentBonus;
                    UpdateText(CurrentBonus);
                    _countTween = null;
                });

            _punchTween = textTransform
                .DOPunchScale(
                    Vector3.one * _punchScale,
                    _punchDuration,
                    1,
                    0f)
                .OnComplete(() =>
                {
                    textTransform.localScale = _initialTextScale;
                    _punchTween = null;
                });
        }

        private void UpdateText(float value)
        {
            if (_type.IsSpecial())
            {
                if (_localizedBonusText != null)
                {
                    _localizedBonusText.SetKey(
                        GetSpecialLocalizationKey());
                }

                return;
            }

            if (_bonusText == null)
            {
                return;
            }

            if (_type == UpgradeType.FireRate ||
                _type == UpgradeType.BallSpeed)
            {
                _bonusText.text = $"+{value:0}%";
                return;
            }

            int intValue = Mathf.RoundToInt(value);
            _bonusText.text = $"+{intValue}";
        }

        private string GetSpecialLocalizationKey()
        {
            switch (_type)
            {
                case UpgradeType.ExplosiveBalls:
                    return LocalizationKeys.ExplosiveBallsGate;

                case UpgradeType.PiercingBalls:
                    return LocalizationKeys.PiercingBallsGate;

                case UpgradeType.FanFire:
                    return LocalizationKeys.FanFireGate;

                case UpgradeType.HeavyBalls:
                    return LocalizationKeys.HeavyBallsGate;

                case UpgradeType.RicochetCombo:
                    return LocalizationKeys.RicochetComboGate;

                default:
                    return string.Empty;
            }
        }
    }
}