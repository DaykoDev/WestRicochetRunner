using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WestRicochet.Infrastructure.Localization;
using WestRicochet.Meta.Milestones;

namespace WestRicochet.UI.Components
{
    public sealed class MilestoneEntryView : MonoBehaviour
    {
        [SerializeField] private MilestoneType _type;
        [SerializeField] private LocalizedText _title;
        [SerializeField] private TMP_Text _progressText;
        [SerializeField] private Slider _progressBar;

        [Header("Claim Button")]
        [SerializeField] private Button _claimButton;
        [SerializeField] private Image _claimCoinIcon;
        [SerializeField] private TMP_Text _claimRewardText;

        public MilestoneType Type => _type;

        public event Action<MilestoneType> ClaimRequested;

        private void OnEnable()
        {
            _claimButton.onClick.AddListener(OnClaimClicked);
        }

        private void OnDisable()
        {
            _claimButton.onClick.RemoveListener(OnClaimClicked);
        }

        public void SetData(
            MilestoneDefinition definition,
            int currentValue,
            bool canClaim)
        {
            int target = definition.TargetValue;
            int displayedValue = Mathf.Min(currentValue, target);

            _title.SetKey(definition.LocalizationKey);

            _progressText.text = $"{displayedValue:N0}/{target:N0}";

            _progressBar.minValue = 0f;
            _progressBar.maxValue = target;
            _progressBar.value = displayedValue;

            _claimRewardText.text = $"+{definition.CoinReward:N0}";

            if (_claimCoinIcon != null)
            {
                _claimCoinIcon.enabled = definition.CoinReward > 0;

                _claimCoinIcon.color = canClaim
                    ? Color.white
                    : _claimButton.colors.disabledColor;
            }

            _claimButton.interactable = canClaim;
        }

        private void OnClaimClicked()
        {
            ClaimRequested?.Invoke(_type);
        }
    }
}