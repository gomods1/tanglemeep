using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The installed-mods list (<see cref="PlayerModManagerUI"/>): the game's own player mods
    /// (sprite and balance packs, installed by hand or from the Steam Workshop), each with an
    /// on/off toggle. The game opens it only from a mouse button on the title screen, so the title
    /// menu gains an "installed mods" row (<see cref="AddTitleRow"/>) and this overlay reads the list:
    /// one row per mod — Enter flips it through its own toggle, K reads its description — then a
    /// close row, which shuts the list the game's way (saving the choice to the options file).
    /// Browsing and uploading on the Steam Workshop itself stay Steam's.
    /// </summary>
    internal sealed class ModBrowserOverlay : IUiOverlay {
        public OverlayId Id => OverlayId.ModBrowser;

        public OverlayResult Handler() {
            return Browser() != null ? OverlayResult.Active(this) : OverlayResult.Inactive;
        }

        private static PlayerModManagerUI Browser() {
            GameMasterScript gms = GameMasterScript.gmsSingleton;
            PlayerModManager manager = PlayerModManager.singleton;
            if (gms == null || !gms.titleScreenGMS || manager == null || manager.modBrowser == null) {
                return null;
            }

            return manager.modBrowser.gameObject.activeInHierarchy ? manager.modBrowser : null;
        }

        public void Build(IOverlayBuilder builder) {
            builder.CaptureInput();
            PlayerModManagerUI browser = Browser();
            if (browser == null) {
                return;
            }

            PlayerMods_ListEntry[] entries = browser.scrollViewContent.GetComponentsInChildren<PlayerMods_ListEntry>();
            builder.AddLabel(
                ControlId.Structural("mods:header"),
                ctx => ctx.Message.Fragment(ModStrings.InstalledMods)
                    .ListItem(entries.Length == 0 ? ModStrings.NoModsInstalled : ModStrings.ModCount(entries.Length))
            );

            foreach (PlayerMods_ListEntry entry in entries) {
                PlayerMods_ListEntry captured = entry;
                builder.AddItem(
                    ControlId.Structural("mods:" + captured.dataPack.modName),
                    new Ui.Graph.NodeVtable {
                        Label = ctx => ctx.Message.Fragment(captured.dataPack.modName)
                            .Fragment(captured.dataPack.enabled ? ModStrings.On : ModStrings.Off),
                        OnClick = (ctx, mods) => {
                            captured.modToggle.isOn = !captured.modToggle.isOn;
                            // The toggle's change event is the game's handler; run it if the scene
                            // did not wire one, so the pack's state always follows the toggle.
                            if (captured.dataPack.enabled != captured.modToggle.isOn) {
                                captured.OnToggleValueChanged();
                            }
                            ctx.Message.Fragment(captured.dataPack.enabled ? ModStrings.On : ModStrings.Off);
                        },
                        OnReadInfo = ctx => ctx.Message.Fragment(GameLabelReader.Clean(captured.dataPack.modDescription)),
                    }
                );
            }

            builder.AddClickable(
                ControlId.Structural("mods:close"),
                ctx => ctx.Message.Fragment(ModStrings.CloseAction),
                (ctx, mods) => {
                    UIManagerScript.PlayCursorSound("UITock");
                    PlayerModManager.singleton.DisableModBrowser();
                }
            );
        }

        /// <summary>The title menu's row that opens the list, when the game offers mods at all (its
        /// workshop button is showing).</summary>
        public static void AddTitleRow(IOverlayBuilder builder) {
            PlayerModManager manager = PlayerModManager.singleton;
            if (!PlatformVariables.ALLOW_PLAYER_MODS || manager == null || manager.modBrowser == null
                || manager.modWorkshopButton == null || !manager.modWorkshopButton.activeInHierarchy) {
                return;
            }

            builder.AddClickable(
                ControlId.Structural("title:mods"),
                ctx => ctx.Message.Fragment(ModStrings.InstalledMods),
                (ctx, mods) => {
                    UIManagerScript.PlayCursorSound("Select");
                    manager.EnableModBrowser();
                }
            );
        }
    }
}
