using System;
using WestRicochet.Meta.Milestones;
using WestRicochet.UI.Components;
using WestRicochet.UI.Screens;

namespace WestRicochet.UI.Presenters
{
    public sealed class MilestonesPresenter : IDisposable
    {
        private readonly MainMenuScreen _mainMenu;
        private readonly MilestonesScreen _screen;
        private readonly MilestoneService _milestones;
        private readonly MainMenuPresenter _mainMenuPresenter;

        public MilestonesPresenter(
            MainMenuScreen mainMenu,
            MilestonesScreen screen,
            MilestoneService milestones,
            MainMenuPresenter mainMenuPresenter)
        {
            _mainMenu = mainMenu;
            _screen = screen;
            _milestones = milestones;
            _mainMenuPresenter = mainMenuPresenter;

            _mainMenu.MilestonesClicked += OnOpened;
            _screen.Closed += OnClosed;

            _milestones.Changed += OnMilestonesChanged;
            _mainMenuPresenter.Exited += OnMainMenuExited;

            if (_screen.MilestoneViews != null)
            {
                foreach (MilestoneEntryView view in _screen.MilestoneViews)
                {
                    if (view != null)
                    {
                        view.ClaimRequested += OnClaimRequested;
                    }
                }
            }

            UpdateBadge();

            _screen.Hide();
        }

        public void Dispose()
        {
            _mainMenu.MilestonesClicked -= OnOpened;
            _screen.Closed -= OnClosed;

            _milestones.Changed -= OnMilestonesChanged;
            _mainMenuPresenter.Exited -= OnMainMenuExited;

            if (_screen.MilestoneViews == null)
            {
                return;
            }

            foreach (MilestoneEntryView view in _screen.MilestoneViews)
            {
                if (view != null)
                {
                    view.ClaimRequested -= OnClaimRequested;
                }
            }
        }

        private void OnMilestonesChanged()
        {
            UpdateBadge();

            if (_screen.gameObject.activeSelf)
            {
                RefreshViews();
            }
        }

        private void UpdateBadge()
        {
            _mainMenu.SetMilestonesBadge(
                _milestones.ClaimableCount);
        }

        private void RefreshViews()
        {
            if (_screen.MilestoneViews == null)
            {
                return;
            }

            foreach (MilestoneEntryView view in _screen.MilestoneViews)
            {
                if (view == null)
                {
                    continue;
                }

                MilestoneDefinition definition = _milestones.GetCurrentDefinition(view.Type);

                if (definition == null)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                view.gameObject.SetActive(true);

                view.SetData(
                    definition,
                    _milestones.GetProgress(view.Type),
                    _milestones.CanClaim(view.Type));
            }
        }

        private void OnOpened()
        {
            _screen.Show();

            UpdateBadge();
            RefreshViews();
        }

        private void OnClosed()
        {
            _screen.Hide();
        }

        private void OnMainMenuExited()
        {
            _screen.Hide();
        }

        private void OnClaimRequested(MilestoneType type)
        {
            _milestones.TryClaim(type);
        }
    }
}