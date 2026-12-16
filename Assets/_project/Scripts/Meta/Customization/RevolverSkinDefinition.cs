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
        [SerializeField] private Material[] _materials;

        public string Id => _id;
        public string LocalizationKey => _localizationKey;
        public int Price => _price;
        public Sprite Icon => _icon;
        public Material[] Materials => _materials;
    }
}