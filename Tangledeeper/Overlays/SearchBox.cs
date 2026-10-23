using System.Collections;
using System.Reflection;
using HarmonyLib;
using Tangledeeper.Speech;
using Tangledeeper.Ui;
using TMPro;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The item search box the inventory, equipment, shop and Item Dreams screens share
    /// (<see cref="TDSearchbar"/>): one row reading the active search, Enter on it types a new one
    /// through <see cref="TextEntry"/>. The game opens the box only by a click (its "Jump to
    /// Searchbar" key is one the mod's keymap reclaims). Writing the box's text fires its change
    /// event, which is the game's own filter: the list the overlay reads narrows to the matches.
    /// Empty text clears the search.
    /// </summary>
    internal static class SearchBox {
        // The active search terms, private on TDSearchbar. A screen's box keeps its old text when the
        // screen reopens, but the game clears the terms then, so the text alone can be stale.
        private static readonly FieldInfo Terms = AccessTools.Field(typeof(TDSearchbar), "searchTerms");

        public static void Add(IOverlayBuilder builder, TMP_InputField field, string key) {
            if (field == null || !field.gameObject.activeInHierarchy) {
                return;
            }

            builder.StartRow(key + ":search");
            builder.AddClickable(
                ControlId.Structural(key + ":search"),
                ctx => ctx.Message.Fragment(ModStrings.Search).ListItem(Current(field) ?? ModStrings.Blank),
                (ctx, mods) => {
                    if (Current(field) == null && !string.IsNullOrEmpty(field.text)) {
                        // Stale text: empty it, so retyping the same words still fires the change.
                        field.text = "";
                    }
                    TextEntry.Begin(field, ModStrings.Search, ctx.Message);
                }
            );
            builder.EndRow();
        }

        // The search in force, or null when nothing is being filtered.
        private static string Current(TMP_InputField field) {
            var terms = Terms.GetValue(null) as ICollection;
            return terms != null && terms.Count > 0 && !string.IsNullOrEmpty(field.text) ? field.text : null;
        }
    }
}
