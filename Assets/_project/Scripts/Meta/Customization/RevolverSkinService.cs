using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Infrastructure.Persistence;

namespace WestRicochet.Meta.Customization
{
    public sealed class RevolverSkinService : IDisposable
    {
        private readonly IReadOnlyList<RevolverSkinDefinition> _skins;
        private readonly Wallet _wallet;
        private readonly HashSet<string> _purchasedIds = new();
        private readonly string _defaultSkinId;

        public RevolverSkinService(
            PlayerSaveData saveData,
            RevolverSkinCatalog catalog,
            Wallet wallet)
        {
            _skins = catalog != null && catalog.Skins != null
                ? catalog.Skins
                : Array.Empty<RevolverSkinDefinition>();

            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _defaultSkinId = catalog.DefaultSkinId;

            string defaultId = GetDefaultSkinId();

            if (defaultId != null)
            {
                _purchasedIds.Add(defaultId);
            }

            if (saveData?.PurchasedSkinIds != null)
            {
                foreach (string id in saveData.PurchasedSkinIds)
                {
                    if (GetDefinition(id) != null)
                    {
                        _purchasedIds.Add(id);
                    }
                }
            }

            SelectedSkinId =
                IsPurchased(saveData?.SelectedRevolverSkinId)
                    ? saveData.SelectedRevolverSkinId
                    : defaultId;

            _wallet.BalanceChanged += OnWalletBalanceChanged;
        }

        public event Action Changed;
        public event Action Purchased;
        public event Action SelectionChanged;
        public event Action BalanceChanged;

        public string SelectedSkinId { get; private set; }

        public RevolverSkinDefinition GetDefinition(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (RevolverSkinDefinition skin in _skins)
            {
                if (skin != null && skin.Id == id)
                {
                    return skin;
                }
            }

            return null;
        }

        public void Dispose()
        {
            _wallet.BalanceChanged -= OnWalletBalanceChanged;
        }

        public RevolverSkinDefinition GetSelectedSkin()
        {
            return GetDefinition(SelectedSkinId);
        }

        public bool IsPurchased(string id)
        {
            return id != null && _purchasedIds.Contains(id);
        }

        public bool IsSelected(string id)
        {
            return SelectedSkinId == id;
        }

        public bool TryPurchase(string id)
        {
            RevolverSkinDefinition skin = GetDefinition(id);

            if (skin == null || IsPurchased(id))
            {
                return false;
            }

            if (skin.Price > 0 &&
                _wallet.TrySpend(skin.Price) == false)
            {
                return false;
            }

            _purchasedIds.Add(id);
            SelectedSkinId = id;

            Purchased?.Invoke();
            Changed?.Invoke();

            return true;
        }

        public bool CanAfford(RevolverSkinDefinition skin)
        {
            return skin != null && (skin.Price <= 0 || _wallet.Balance >= skin.Price);
        }

        public bool Select(string id)
        {
            if (IsPurchased(id) == false || GetDefinition(id) == null)
            {
                return false;
            }

            if (SelectedSkinId == id)
            {
                return true;
            }

            SelectedSkinId = id;

            SelectionChanged?.Invoke();
            Changed?.Invoke();

            return true;
        }

        public void WriteTo(PlayerSaveData data)
        {
            data.PurchasedSkinIds = new string[_purchasedIds.Count];

            _purchasedIds.CopyTo(data.PurchasedSkinIds);

            data.SelectedRevolverSkinId = SelectedSkinId;
        }

        public void ResetProgress()
        {
            _purchasedIds.Clear();

            SelectedSkinId = GetDefaultSkinId();

            if (SelectedSkinId != null)
            {
                _purchasedIds.Add(SelectedSkinId);
            }

            Changed?.Invoke();
        }

        private string GetDefaultSkinId()
        {
            if (string.IsNullOrEmpty(_defaultSkinId) == false &&
                GetDefinition(_defaultSkinId) != null)
            {
                return _defaultSkinId;
            }

            Debug.LogError(
                "RevolverSkinService: default skin is not assigned " +
                "or does not exist in the catalog.");

            return null;
        }

        private void OnWalletBalanceChanged(int _)
        {
            BalanceChanged?.Invoke();
        }
    }
}