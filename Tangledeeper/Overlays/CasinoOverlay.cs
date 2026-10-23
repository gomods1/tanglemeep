using HarmonyLib;
using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;
using Tangledeeper.Ui.Graph;
using TMPro;
using UIObject = UIManagerScript.UIObject;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The casino tables (<c>UIManagerScript.casinoGameOpen</c>): slots, blackjack and cee-lo. The bet
    /// is picked in the dealer's conversation before the table opens (the dialog overlay reads that);
    /// the table itself is a small panel of text (header with bet and gold, the hands or dice, the
    /// result) plus two to three buttons the game swaps as a round starts and ends (play / exit, then
    /// hit / stay or roll).
    ///
    /// <para>Re-presented as an owned vertical list: a status line first (the game's own header, hand
    /// and result texts), then whichever buttons the game currently shows. Activating a button drives
    /// the game's own submit on it, then speaks what changed — the hands or dice and the result — since
    /// a round resolves synchronously inside that call. When a round starts or ends the button set
    /// swaps, so focus is moved to the first button of the new set.</para>
    /// </summary>
    internal sealed class CasinoOverlay : IUiOverlay {
        // The tables' buttons and the slots result line are private statics of UIManagerScript.
        private static readonly AccessTools.FieldRef<UIObject> BlackjackPlayGame = StaticRef<UIObject>("blackjackPlayGame");
        private static readonly AccessTools.FieldRef<UIObject> BlackjackHit = StaticRef<UIObject>("blackjackHit");
        private static readonly AccessTools.FieldRef<UIObject> BlackjackStay = StaticRef<UIObject>("blackjackStay");
        private static readonly AccessTools.FieldRef<UIObject> BlackjackExit = StaticRef<UIObject>("blackjackExit");
        private static readonly AccessTools.FieldRef<UIObject> SlotsPlayGame = StaticRef<UIObject>("slotsPlayGame");
        private static readonly AccessTools.FieldRef<UIObject> SlotsExit = StaticRef<UIObject>("slotsExit");
        private static readonly AccessTools.FieldRef<TextMeshProUGUI> SlotsBet = StaticRef<TextMeshProUGUI>("slotsBet");

        private static AccessTools.FieldRef<T> StaticRef<T>(string name) {
            return AccessTools.StaticFieldRefAccess<T>(AccessTools.Field(typeof(UIManagerScript), name));
        }

        public OverlayId Id => OverlayId.Casino;

        public OverlayResult Handler() {
            return UIManagerScript.casinoGameOpen && CasinoScript.curGame != null
                ? OverlayResult.Active(this)
                : OverlayResult.Inactive;
        }

        private static bool Slots() {
            return CasinoScript.curGameType == CasinoGameType.SLOTS;
        }

        public void Build(IOverlayBuilder builder) {
            builder.CaptureInput();

            builder.AddLabel(
                ControlId.Structural("casino:status"),
                ctx => {
                    Text(ctx.Message, Slots() ? UIManagerScript.slotsHeader : UIManagerScript.blackjackHeader);
                    Round(ctx.Message, reels: false);
                }
            );

            foreach (UIObject button in Buttons()) {
                if (!Shown(button)) {
                    continue;
                }

                UIObject captured = button;
                builder.AddClickable(
                    ButtonId(button),
                    ctx => ctx.Message.Fragment(GameLabelReader.ReadLabel(captured)),
                    (ctx, mods) => Press(ctx, captured)
                );
            }
        }

        /// <summary>Drive the game's own submit on <paramref name="button"/> (it reads the focused
        /// dialog button, so focus is synced first), then speak the round's new state.</summary>
        private static void Press(OverlayCtx ctx, UIObject button) {
            bool exit = button == SlotsExit() || button == BlackjackExit();
            UIManagerScript.ChangeUIFocusAndAlignCursor(button);
            button.mySubmitFunction?.Invoke(button.onSubmitValue);
            if (exit || !UIManagerScript.casinoGameOpen) {
                return;
            }

            Round(ctx.Message, reels: Slots());
            ctx.Controller?.SuggestMove(FirstButtonAfter());
        }

        /// <summary>The first button the table shows now; the set swaps as a round starts or ends.</summary>
        private static ControlId FirstButtonAfter() {
            foreach (UIObject button in Buttons()) {
                if (Shown(button)) {
                    return ButtonId(button);
                }
            }

            return null;
        }

        /// <summary>The current table's buttons in screen order, shown or not.</summary>
        private static UIObject[] Buttons() {
            return Slots()
                ? new[] { SlotsPlayGame(), SlotsExit() }
                : new[] { BlackjackPlayGame(), BlackjackHit(), BlackjackStay(), BlackjackExit() };
        }

        private static bool Shown(UIObject button) {
            return button != null && button.gameObj != null && button.gameObj.activeSelf;
        }

        private static ControlId ButtonId(UIObject button) {
            return ControlId.Structural("casino:btn:" + button.gameObj.name);
        }

        /// <summary>The round's texts: the slot reels and result, or the two hands (or dice) and the
        /// result line, all as the game wrote them.</summary>
        private static void Round(MessageBuilder message, bool reels) {
            if (Slots()) {
                if (reels && CasinoScript.curGame is SlotsGame slots && slots.slotResults != null) {
                    message.Fragment(ModStrings.SlotReels(
                        slots.slotResults[0] + 1, slots.slotResults[1] + 1, slots.slotResults[2] + 1));
                }

                Text(message, SlotsBet());
                return;
            }

            Text(message, UIManagerScript.blackjackPlayerHand);
            Text(message, UIManagerScript.blackjackDealerHand);
            Text(message, UIManagerScript.blackjackResults);
        }

        private static void Text(MessageBuilder message, TextMeshProUGUI text) {
            string clean = text != null ? GameLabelReader.Clean(text.text) : null;
            if (!string.IsNullOrEmpty(clean)) {
                message.Fragment(clean);
            }
        }
    }
}
