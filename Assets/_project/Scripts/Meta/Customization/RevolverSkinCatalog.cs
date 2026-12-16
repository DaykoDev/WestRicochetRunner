using System;
using System.Collections.Generic;
using UnityEngine;

namespace WestRicochet.Meta.Customization
{
    [CreateAssetMenu(
        fileName = "RevolverSkinCatalog",
        menuName = "Game/Meta/Revolver Skin Catalog")]
    public sealed class RevolverSkinCatalog : ScriptableObject
    {
        [SerializeField] private RevolverSkinDefinition[] _skins;
        [SerializeField] private string _defaultSkinId;

        public string DefaultSkinId => _defaultSkinId;
        public IReadOnlyList<RevolverSkinDefinition> Skins => _skins;
    }
}