namespace Tangledeeper.Ui {
    /// <summary>
    /// Safe read of the game's per-tab window state. <c>UIManagerScript.GetWindowState</c> indexes
    /// <c>gameWindowStates</c>, which only exists once the gameplay scene's <c>UIManagerScript.Awake</c>
    /// has run — at the title screen it is null and the raw call throws. Overlay handlers are polled
    /// every frame in every scene, so they must ask through here.
    /// </summary>
    internal static class GameWindows {
        public static bool IsOpen(UITabs tab) {
            bool[] states = UIManagerScript.gameWindowStates;
            return states != null && states[(int)tab];
        }

        /// <summary>The game's <c>AnyInteractableWindowOpen</c>, safe outside the gameplay scene, where
        /// only a dialog box can be up (the game's version reads the tab array first and throws).</summary>
        public static bool AnyInteractableOpen() {
            return UIManagerScript.gameWindowStates != null
                ? UIManagerScript.AnyInteractableWindowOpen()
                : UIManagerScript.dialogBoxOpen;
        }
    }
}
