using System.Collections.Generic;
using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;
using Tangledeeper.Util;
using UnityEngine.UI;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// A language row appended to the title main menu. The game's only language picker is the flag
    /// dropdown in the title screen's corner (<see cref="LanguageSelector"/>), which only the mouse
    /// can open, and it has no other language setting (it auto-detects Chinese and nothing else).
    ///
    /// <para>The row's first node names the current language; the languages follow it to the right,
    /// one per language. Confirming one invokes that flag button's own <c>onClick</c> — the game's
    /// wiring, which stores the choice, saves the prefs, plays the sound, and writes its "please
    /// restart" note into <see cref="LanguageSelector.resultsText"/>, which is then spoken. Like a
    /// mouse click on the flag, the change takes effect when the game is restarted.</para>
    /// </summary>
    internal static class TitleLanguageRow {
        // Build runs every tick; report a missing selector once, not per frame.
        private static bool _warnedMissing;

        public static void Build(IOverlayBuilder builder) {
            if (!PlatformVariables.ALLOW_TITLE_SCREEN_LANGUAGE_SELECTION) {
                return;
            }

            LanguageSelector selector = UnityEngine.Object.FindObjectOfType<LanguageSelector>();
            if (selector == null || selector.languageButtons == null) {
                if (!_warnedMissing) {
                    _warnedMissing = true;
                    Log.Warn("Title language row: no active LanguageSelector on the title screen");
                }
                return;
            }

            builder.StartRow();
            builder.AddLabel(
                ControlId.Structural("lang:header"),
                ctx => ctx.Message
                    .Fragment(ModStrings.LanguageHeader(ModStrings.LanguageName(StringManager.gameLanguage.ToString())))
                    .ListItem(ModStrings.LanguageHint)
            );

            foreach (LanguageSelectorButton button in Choices(selector)) {
                LanguageSelectorButton captured = button;
                string code = captured.lang.ToString();
                builder.AddClickable(
                    ControlId.Structural("lang:" + code),
                    ctx => {
                        if (StringManager.gameLanguage == captured.lang) {
                            ctx.Message.Fragment(ModStrings.Selected);
                        }
                        ctx.Message.Fragment(ModStrings.LanguageName(code));
                    },
                    (ctx, mods) => Choose(captured, selector, ctx)
                );
            }
            builder.EndRow();
        }

        // One button per language. Japanese has two, the pixel and the vector font; offer one, the
        // vector font (the font is all that differs, and the game marks it as the smoother one).
        private static List<LanguageSelectorButton> Choices(LanguageSelector selector) {
            var result = new List<LanguageSelectorButton>();
            foreach (LanguageSelectorButton button in selector.languageButtons) {
                if (button == null) {
                    continue;
                }
                int existing = result.FindIndex(b => b.lang == button.lang);
                if (existing < 0) {
                    result.Add(button);
                } else if (button.isVectorFont && !result[existing].isVectorFont) {
                    result[existing] = button;
                }
            }
            return result;
        }

        private static void Choose(LanguageSelectorButton button, LanguageSelector selector, OverlayCtx ctx) {
            Button uiButton = button.GetComponent<Button>();
            if (uiButton == null) {
                Log.Warn("Title language row: language button " + button.name + " has no Button");
                return;
            }

            uiButton.onClick.Invoke();
            string note = selector.resultsText != null ? GameLabelReader.Clean(selector.resultsText.text) : null;
            ctx.Message.Fragment(ModStrings.LanguageName(button.lang.ToString()));
            if (!string.IsNullOrEmpty(note)) {
                ctx.Message.Fragment(note);
            }
        }
    }
}
