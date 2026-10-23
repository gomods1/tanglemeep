using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The end credits (<c>CreditRollScript</c>), rolled after either campaign's ending. A scrolling
    /// text crawl with no controls beyond Escape (back to the title) and any key (scroll faster).
    /// Re-presented as a short owned list read with up/down: how to leave, the team credits, and the
    /// closing message — the game's own credit strings. The long backer lists are left out.
    ///
    /// <para>It captures input so the arrow keys read the list; Escape is not ours, so it still
    /// reaches the game and returns to the title.</para>
    /// </summary>
    internal sealed class CreditsOverlay : IUiOverlay {
        public OverlayId Id => OverlayId.Credits;

        public OverlayResult Handler() {
            UIManagerScript ums = UIManagerScript.singletonUIMS;
            return ums != null && ums.creditsRoll != null && ums.creditsRoll.creditsRolling
                ? OverlayResult.Active(this)
                : OverlayResult.Inactive;
        }

        public void Build(IOverlayBuilder builder) {
            builder.CaptureInput();
            builder.AddLabel(ControlId.Structural("credits:hint"), ctx => ctx.Message.Fragment(ModStrings.CreditsHint));
            builder.AddLabel(ControlId.Structural("credits:team"), ctx => ctx.Message.Fragment(GameString("credits_team")));
            builder.AddLabel(ControlId.Structural("credits:final"), ctx => ctx.Message.Fragment(GameString("credits_final")));
        }

        private static string GameString(string refName) {
            return GameLabelReader.Clean(StringManager.GetString(refName));
        }
    }
}
