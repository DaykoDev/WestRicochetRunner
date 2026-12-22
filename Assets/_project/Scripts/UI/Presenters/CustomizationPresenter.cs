using System;
using WestRicochet.Gameplay.Player.Visuals;
using WestRicochet.Meta.Customization;
using WestRicochet.UI.Components;
using WestRicochet.UI.Screens;

namespace WestRicochet.UI.Presenters
{
    public sealed class CustomizationPresenter : IDisposable
    {
        private readonly MainMenuScreen _mainMenu;
        private readonly CustomizationScreen _screen;
        private readonly RevolverSkinService _skins;
        private readonly RevolverSkinApplier _skinApplier;
        private readonly CustomizationCameraController _camera;
        private readonly MainMenuPresenter _mainMenuPresenter;

        public CustomizationPresenter(
            MainMenuScreen mainMenu,
            CustomizationScreen screen,
            RevolverSkinService skins,
            RevolverSkinApplier skinApplier,
            CustomizationCameraController camera,
            MainMenuPresenter mainMenuPresenter)
        {
            _mainMenu = mainMenu;
            _screen = screen;
            _skins = skins;
            _skinApplier = skinApplier;
            _camera = camera;
            _mainMenuPresenter = mainMenuPresenter;

            _mainMenu.CustomizationClicked += OnOpened;
            _screen.Closed += OnClosed;

            _skins.Changed += OnSkinsChanged;
            _skins.BalanceChanged += OnBalanceChanged;
            _mainMenuPresenter.Exited += OnMainMenuExited;

            foreach (RevolverSkinEntryView view in _screen.SkinViews)
            {
                if (view == null)
                {
                    continue;
                }

                view.ActionRequested += OnActionRequested;
            }

            Refresh();
            _screen.Hide();
        }

        public void Dispose()
        {
            _mainMenu.CustomizationClicked -= OnOpened;
            _screen.Closed -= OnClosed;

            _skins.Changed -= OnSkinsChanged;
            _skins.BalanceChanged -= OnBalanceChanged;
            _mainMenuPresenter.Exited -= OnMainMenuExited;

            foreach (RevolverSkinEntryView view in _screen.SkinViews)
            {
                if (view == null)
                {
                    continue;
                }

                view.ActionRequested -= OnActionRequested;
            }
        }

        private void Refresh()
        {
            if (_screen.SkinViews == null)
            {
                return;
            }

            foreach (RevolverSkinEntryView view in _screen.SkinViews)
            {
                if (view == null)
                {
                    continue;
                }

                RevolverSkinDefinition skin = _skins.GetDefinition(view.SkinId);

                if (skin == null)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                view.gameObject.SetActive(true);

                view.SetData(
                    skin,
                    _skins.IsPurchased(skin.Id),
                    _skins.IsSelected(skin.Id),
                    _skins.CanAfford(skin));
            }
        }

        private void OnOpened()
        {
            _skinApplier.ApplySelected();
            Refresh();

            _mainMenu.Hide();
            _screen.Show();
            _camera.ShowPreview();
        }

        private void OnClosed()
        {
            _screen.Hide();
            _skinApplier.ApplySelected();

            _camera.Restore();
            _mainMenu.Show();

            Refresh();

            _mainMenuPresenter.RefreshWalletState();
        }

        private void OnMainMenuExited()
        {
            _screen.Hide();

            _skinApplier.ApplySelected();
            _camera.Restore();
        }

        private void OnActionRequested(string skinId)
        {
            if (_skins.IsPurchased(skinId))
            {
                _skins.Select(skinId);
            }
            else
            {
                _skins.TryPurchase(skinId);
            }
        }

        private void OnSkinsChanged()
        {
            _skinApplier.ApplySelected();

            if (_screen.gameObject.activeSelf)
            {
                Refresh();
            }
        }

        private void OnBalanceChanged()
        {
            if (_screen.gameObject.activeSelf)
            {
                Refresh();
            }
        }
    }
}