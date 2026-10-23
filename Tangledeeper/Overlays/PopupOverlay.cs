using LapinerTools.Steam.UI;
using LapinerTools.uMyGUI;
using Tangledeeper.Focus;
using Tangledeeper.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The title screen's uMyGUI popups — the daily/weekly challenge leaderboards, the Steam message
    /// box, the Steam Workshop browser. They are mouse widgets with nothing in the game's keyboard
    /// focus, so this reads the shown popup top to bottom: each score entry is one row (rank, name,
    /// score), each text a row, each button a row Enter presses (its own click handler). Escape
    /// still closes the leaderboard through the game's own Cancel check.
    /// </summary>
    internal sealed class PopupOverlay : IUiOverlay {
        public OverlayId Id => OverlayId.Popup;

        public OverlayResult Handler() {
            return Shown() != null ? OverlayResult.Active(this) : OverlayResult.Inactive;
        }

        // The popup on screen, or null. The manager's Instance getter creates one when none exists,
        // so ask whether it is set first.
        private static uMyGUI_Popup Shown() {
            if (!uMyGUI_PopupManager.IsInstanceSet) {
                return null;
            }
            foreach (uMyGUI_Popup popup in uMyGUI_PopupManager.Instance.Popups) {
                if (popup != null && popup.IsShown) {
                    return popup;
                }
            }
            return null;
        }

        public void Build(IOverlayBuilder builder) {
            builder.CaptureInput();
            uMyGUI_Popup popup = Shown();
            if (popup == null) {
                return;
            }

            int index = 0;
            Walk(builder, popup.transform, ref index);
        }

        // Depth first, in on-screen order. A button or a score entry is one row with everything under
        // it; any other text is a row of its own.
        private static void Walk(IOverlayBuilder builder, Transform t, ref int index) {
            if (!t.gameObject.activeInHierarchy) {
                return;
            }

            Button button = t.GetComponent<Button>();
            if (button != null) {
                string label = TextUnder(t);
                if (button.interactable && !string.IsNullOrEmpty(label)) {
                    Button captured = button;
                    builder.AddClickable(
                        ControlId.Structural("popup:" + index++),
                        ctx => ctx.Message.Fragment(label),
                        (ctx, mods) => captured.onClick.Invoke()
                    );
                }
                return;
            }

            if (t.GetComponent<SteamLeaderboardsScoreEntryNode>() != null) {
                string entry = TextUnder(t);
                if (!string.IsNullOrEmpty(entry)) {
                    builder.AddLabel(ControlId.Structural("popup:" + index++), ctx => ctx.Message.Fragment(entry));
                }
                return;
            }

            string text = OwnText(t);
            if (!string.IsNullOrEmpty(text)) {
                builder.AddLabel(ControlId.Structural("popup:" + index++), ctx => ctx.Message.Fragment(text));
            }
            foreach (Transform child in t) {
                Walk(builder, child, ref index);
            }
        }

        private static string OwnText(Transform t) {
            TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
            if (tmp != null && tmp.enabled) {
                return GameLabelReader.Clean(tmp.text);
            }
            Text text = t.GetComponent<Text>();
            return text != null && text.enabled ? GameLabelReader.Clean(text.text) : null;
        }

        // Every visible text under t, joined: a score entry's rank, name and score; a button's caption.
        private static string TextUnder(Transform t) {
            var parts = new System.Collections.Generic.List<string>();
            Collect(t, parts);
            return parts.Count > 0 ? string.Join(", ", parts.ToArray()) : null;
        }

        private static void Collect(Transform t, System.Collections.Generic.List<string> parts) {
            if (!t.gameObject.activeInHierarchy) {
                return;
            }
            string own = OwnText(t);
            if (!string.IsNullOrEmpty(own)) {
                parts.Add(own);
            }
            foreach (Transform child in t) {
                Collect(child, parts);
            }
        }
    }
}
