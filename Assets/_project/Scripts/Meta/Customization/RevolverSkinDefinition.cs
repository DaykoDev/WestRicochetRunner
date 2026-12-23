using System;
using UnityEngine;

namespace WestRicochet.Meta.Customization
{
    [Serializable]
    public sealed class RevolverSkinDefinition
    {
        [SerializeField] private string _id;
        [SerializeField] private string _localizationKey;
        [SerializeField, Min(0)] private int _price;
        [SerializeField] private Sprite _icon;

        [Header("Audio")]
        [SerializeField] private AudioClip[] _shotClips;
        [SerializeField, Min(0f)] private float _shotVolumeMultiplier = 1f;

        public string Id => _id;
        public string LocalizationKey => _localizationKey;
        public int Price => _price;
        public Sprite Icon => _icon;
        public AudioClip[] ShotClips => _shotClips;
        public float ShotVolumeMultiplier => _shotVolumeMultiplier;
    }
}