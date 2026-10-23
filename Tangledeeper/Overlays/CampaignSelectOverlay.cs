using System.Reflection;
using HarmonyLib;
using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The campaign choice at the start of a new game when Legend of Shara is installed
    /// (<c>UI_CampaignSelect</c>, the <c>CAMPAIGNSELECT</c> stage): two portraits, Mirai and Shara,
    /// with an explanation of the highlighted one. It has no <c>uiObjectFocus</c> at all — the game
    /// tracks a private <c>currentChoice</c> and polls its own keys from <c>GameMasterScript.Update</c>,
    /// a path the mod's title pump does not gate.
    ///
    /// <para>So this overlay does not capture input (capturing would let Enter confirm twice, once
    /// through the game and once through us). The game drives the choice with its own keys, and
    /// this overlay follows <c>currentChoice</c>: one node keyed by it, reading the screen's title
    /// and how to choose until something is highlighted, then the highlighted campaign's label and
    /// explanation — all the game's own strings.</para>
    /// </summary>
    internal sealed class CampaignSelectOverlay : IUiOverlay {
        // A private field of a private enum type, so read it boxed through reflection.
        private static readonly FieldInfo CurrentChoice = AccessTools.Field(typeof(UI_CampaignSelect), "currentChoice");

        public OverlayId Id => OverlayId.CampaignSelect;

        public OverlayResult Handler() {
            return Screen() != null ? OverlayResult.Active(this) : OverlayResult.Inactive;
        }

        private static UI_CampaignSelect Screen() {
            GameMasterScript gms = GameMasterScript.gmsSingleton;
            UIManagerScript ums = UIManagerScript.singletonUIMS;
            if (gms == null || !gms.titleScreenGMS || ums == null
                || TitleScreenScript.CreateStage != CreationStages.CAMPAIGNSELECT) {
                return null;
            }

            UI_CampaignSelect screen = ums.campaignSelectManager;
            return screen != null && screen.gameObject.activeInHierarchy ? screen : null;
        }

        public void Build(IOverlayBuilder builder) {
            UI_CampaignSelect screen = Screen();
            if (screen == null) {
                return;
            }

            // The enum is private; its names are none / mirai / shara.
            string choice = CurrentChoice.GetValue(screen).ToString();
            ControlId id = ControlId.Structural("campaign:" + choice);
            builder.AddLabel(id, ctx => {
                switch (choice) {
                    case "mirai":
                        ctx.Message.Fragment(GameString("exp_campaign_select_label_mirai"));
                        ctx.Message.ListItem(GameString("exp_campaign_select_info_mirai"));
                        break;
                    case "shara":
                        ctx.Message.Fragment(GameString("exp_campaign_select_label_shara"));
                        ctx.Message.ListItem(GameString("exp_campaign_select_info_shara"));
                        break;
                    default:
                        ctx.Message.Fragment(GameString("exp_campaign_select_title"));
                        ctx.Message.ListItem(ModStrings.CampaignHint);
                        break;
                }
            });
            builder.SetStart(id);
        }

        private static string GameString(string refName) {
            return GameLabelReader.Clean(StringManager.GetString(refName));
        }
    }
}
