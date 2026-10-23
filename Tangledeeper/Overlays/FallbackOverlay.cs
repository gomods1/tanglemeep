using System.Collections.Generic;
using System.Text.RegularExpressions;
using Tangledeeper.Focus;
using Tangledeeper.Ui;
using Tangledeeper.Util;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The bottom-of-stack reader for any game screen no dedicated overlay claims. It does not
    /// capture input: the game keeps driving the screen with its own keys (arrows walk its focus
    /// graph and run each control's select action, Enter confirms, Escape backs out), and this
    /// overlay follows the game's validated focus and speaks the focused control — its label, the
    /// name of the item or ability it holds, or failing both its object name. No screen is ever
    /// silent or a dead end; dedicated overlays above this one give the richer readings.
    ///
    /// <para>Each distinct screen it ends up reading is logged once, so a screen that deserves a
    /// dedicated overlay shows up in the log instead of going unnoticed.</para>
    /// </summary>
    internal sealed class FallbackOverlay : IUiOverlay {
        private static readonly HashSet<string> LoggedScreens = new HashSet<string>();

        public OverlayId Id => OverlayId.Fallback;

        /// <summary>
        /// Active when there is a live focused UI element no overlay above claimed AND the game is
        /// actually presenting an interactive UI. Reads the focus watcher's published
        /// <see cref="Controls.FocusWatcher.CurrentFocus"/> — the single, edge-detected, validated
        /// focus — never the raw <c>uiObjectFocus</c> (the game leaves that dangling on a closed
        /// dialog's control).
        ///
        /// <para>The extra <see cref="UIManagerScript.AnyInteractableWindowOpen"/> gate matters
        /// because <c>activeInHierarchy</c> alone is not enough: some dialogs tear down
        /// non-atomically — the banker's, for one, flips <c>dialogBoxOpen</c> false but leaves its
        /// focused button active in the hierarchy for ~9 more frames. AnyInteractableWindowOpen
        /// flips false in lockstep with <c>dialogBoxOpen</c>, so this reader does not latch onto
        /// that lingering button. (When a real dialog/window is open, the dedicated overlay above
        /// us claims it first, so this gate never suppresses a screen we actually support.)</para>
        /// </summary>
        public OverlayResult Handler() {
            UIManagerScript.UIObject focus = Controls.FocusWatcher.CurrentFocus;
            if (focus == null || !GameWindows.AnyInteractableOpen()) {
                return OverlayResult.Inactive;
            }

            string screen = focus.gameObj.transform.root.name + "/" + focus.gameObj.name;
            if (LoggedScreens.Add(screen)) {
                Log.Info("Fallback reader on a screen with no dedicated overlay; focus " + screen);
            }

            return OverlayResult.Active(this);
        }

        public void Build(IOverlayBuilder builder) {
            UIManagerScript.UIObject focus = Controls.FocusWatcher.CurrentFocus;
            if (focus == null) {
                return;
            }

            // One node keyed by the focused object: when the game moves its focus the node changes
            // and the new control is spoken.
            ControlId id = ControlId.ForObject(focus);
            builder.AddLabel(id, ctx => ctx.Message.Fragment(Describe(focus)));
            builder.SetStart(id);
        }

        // Splits an object name like "BlackjackHit" or "exit_button" into words.
        private static readonly Regex WordBreak = new Regex("(?<=[a-z0-9])(?=[A-Z])|[_\\-]+", RegexOptions.Compiled);

        private static string Describe(UIManagerScript.UIObject focus) {
            string label = GameLabelReader.ReadLabel(focus);
            if (!string.IsNullOrEmpty(label)) {
                return label;
            }

            Switch_InvItemButton holder = focus.gameObj.GetComponent<Switch_InvItemButton>();
            ISelectableUIObject held = holder != null ? holder.GetContainedData() : null;
            if (held != null) {
                string name = GameLabelReader.Clean(held.GetNameForUI());
                if (!string.IsNullOrEmpty(name)) {
                    return name;
                }
            }

            return WordBreak.Replace(focus.gameObj.name, " ").Trim();
        }
    }
}
