using UnityEngine;
using WestRicochet.Meta.Milestones;

namespace WestRicochet.UI
{
    public sealed class MilestoneClaimFeedback : MonoBehaviour
    {
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _coinClip;

        private MilestoneService _milestones;

        public void Bind(MilestoneService milestones)
        {
            Unbind();

            _milestones = milestones;

            if (_milestones != null)
            {
                _milestones.RewardClaimed += OnMilestoneClaimed;
            }
        }

        private void OnMilestoneClaimed()
        {
            if (_audioSource == null || _coinClip == null)
            {
                return;
            }

            _audioSource.PlayOneShot(_coinClip);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_milestones != null)
            {
                _milestones.RewardClaimed -= OnMilestoneClaimed;
                _milestones = null;
            }
        }
    }
}