using Tangledeeper.Ui;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The title-screen main menu (NEW GAME / CONTINUE / QUIT / COMMUNITY / MANAGE DATA). It is
    /// a dialog box like the narrative dialogs, but it is its own screen, so it gets its own
    /// overlay rather than a heuristic inside <see cref="DialogOverlay"/> guessing menu-vs-dialog.
    /// Identified concretely by the creation stage being <c>TITLESCREEN</c> (the menu's stage;
    /// the narrative/creation dialogs run at other stages). Registered above
    /// <see cref="DialogOverlay"/> so it wins while both are nominally active on the menu.
    ///
    /// <para>Reads the menu buttons only — the menu's dialog "body" is a placeholder ("(ok)"),
    /// not content — and owns input, so navigation reads each button and Enter confirms it
    /// through the game (the title hook drives it, with held-key suppression so a held arrow
    /// cannot double-step).</para>
    ///
    /// <para>Below the buttons sit the mod's language row (<see cref="TitleLanguageRow"/>) and
    /// installed-mods row (<see cref="ModBrowserOverlay"/>), standing in for the game's mouse-only
    /// flag dropdown and mod button.</para>
    /// </summary>
    internal sealed class TitleMenuOverlay : IUiOverlay, ISubIdentified {
        public OverlayId Id => OverlayId.TitleMenu;

        public OverlayResult Handler() {
            bool onTitle = GameMasterScript.gmsSingleton != null
                && GameMasterScript.gmsSingleton.titleScreenGMS;
            return onTitle
                && TitleScreenScript.CreateStage == CreationStages.TITLESCREEN
                && UIManagerScript.dialogBoxOpen
                && !OwnedChoices.HasContentBody()
                ? OverlayResult.Active(this)
                : OverlayResult.Inactive;
        }

        public void Build(IOverlayBuilder builder) {
            OwnedChoices.BuildButtonsOnly(builder);
            TitleLanguageRow.Build(builder);
            ModBrowserOverlay.AddTitleRow(builder);
        }

        // The menu box is reused in place (e.g. a first-run prompt's buttons swap to the main menu's),
        // and its controls are structural ids, so a content change must re-announce as a fresh open.
        public string SubIdentity() {
            return OwnedChoices.SubIdentity();
        }
    }
}
