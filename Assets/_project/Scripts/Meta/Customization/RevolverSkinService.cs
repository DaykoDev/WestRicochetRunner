using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Rewards;
using WestRicochet.Infrastructure.Persistence;

namespace WestRicochet.Meta.Customization
{
    public sealed class RevolverSkinService : IDisposable
    {
        private readonly Dictionary<string, RevolverSkinDefinition> _skinsById = new();
        private readonly Wallet _wallet;
        private readonly HashSet<string> _purchasedIds = new();
        private readonly string _defaultSkinId;

        public RevolverSkinService(PlayerSaveData saveData, RevolverSkinCatalog catalog, Wallet wallet)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));

            RegisterSkins(catalog);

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

            SelectedSkinId = IsPurchased(saveData?.SelectedRevolverSkinId)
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

            return _skinsById.TryGetValue(id, out RevolverSkinDefinition skin)
                ? skin
                : null;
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
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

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

        private void RegisterSkins(RevolverSkinCatalog catalog)
        {
            if (catalog.Skins == null)
            {
                return;
            }

            foreach (RevolverSkinDefinition skin in catalog.Skins)
            {
                if (skin == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(skin.Id))
                {
                    Debug.LogError("RevolverSkinService: skin with an empty id is skipped.");

                    continue;
                }

                if (_skinsById.ContainsKey(skin.Id))
                {
                    Debug.LogError(
                        $"RevolverSkinService: duplicate skin id '{skin.Id}'. " +
                        "The first definition is kept.");

                    continue;
                }

                _skinsById.Add(skin.Id, skin);
            }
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