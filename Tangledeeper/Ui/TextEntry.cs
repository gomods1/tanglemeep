using System.Text;
using Tangledeeper.Controls;
using Tangledeeper.Speech;
using TMPro;
using UnityEngine;

namespace Tangledeeper.Ui {
    /// <summary>
    /// Typing into one of the game's text boxes (the character name, a monster's name, any dialog
    /// with a text field). The game's <c>TMP_InputField</c>s need real keyboard focus and give no
    /// spoken feedback, so the mod runs its own edit mode: while active it owns every key (title and
    /// in-game), echoes each typed character, speaks what Backspace removes, writes the result into
    /// the game's field on Enter — where the game reads it on its own confirm — and leaves the field
    /// untouched on Escape. The existing text starts selected, like a field that just got focus, so
    /// typing replaces it; Right arrow keeps it to add to its end. Letters (Shift for capitals),
    /// digits, space, hyphen, apostrophe and period are accepted: what names need.
    /// </summary>
    internal static class TextEntry {
        private static TMP_InputField _field;
        private static readonly StringBuilder Buffer = new StringBuilder();
        // The existing text starts "selected", as in an edit field that just got focus: the first
        // typed character replaces it, a first Backspace clears it.
        private static bool _selected;

        public static bool Active => _field != null;

        /// <summary>Start editing <paramref name="field"/>, announced as <paramref name="what"/>.</summary>
        public static void Begin(TMP_InputField field, string what, MessageBuilder message) {
            if (field == null) {
                message.Fragment(ModStrings.TextBoxUnsupported);
                return;
            }
            _field = field;
            Buffer.Length = 0;
            Buffer.Append(field.text ?? "");
            _selected = Buffer.Length > 0;
            message.Fragment(ModStrings.Editing).Fragment(what)
                .ListItem(Buffer.Length > 0 ? Buffer.ToString() : ModStrings.Blank)
                .Fragment(_selected ? ModStrings.Selected : null)
                .ListItem(ModStrings.TextEntryHint);
        }

        /// <summary>Apply one edit action and return what to speak.</summary>
        public static MessageBuilder Apply(ModInputAction action) {
            if (!Active) {
                return null;
            }
            var message = new MessageBuilder();
            switch (action.Kind) {
                case ModInputKind.TextChar:
                    if (_selected) {
                        Buffer.Length = 0;
                        _selected = false;
                    }
                    int limit = _field.characterLimit;
                    if (limit > 0 && Buffer.Length >= limit) {
                        return message.Fragment(ModStrings.TextFull);
                    }
                    char c = (char)action.Dx;
                    Buffer.Append(c);
                    return message.Fragment(CharName(c));
                case ModInputKind.TextBackspace:
                    if (_selected) {
                        Buffer.Length = 0;
                        _selected = false;
                        return message.Fragment(ModStrings.Cleared);
                    }
                    if (Buffer.Length == 0) {
                        return message.Fragment(ModStrings.Blank);
                    }
                    char removed = Buffer[Buffer.Length - 1];
                    Buffer.Length--;
                    return message.Fragment(ModStrings.Deleted).Fragment(CharName(removed));
                case ModInputKind.TextKeep:
                    // Right arrow / End: keep the existing text and add to its end.
                    _selected = false;
                    return message.Fragment(ModStrings.EndOfText);
                case ModInputKind.TextReadAll:
                    return message.Fragment(Buffer.Length > 0 ? Buffer.ToString() : ModStrings.Blank);
                case ModInputKind.TextCommit:
                    string text = Buffer.ToString().Trim();
                    _field.text = text;
                    _field = null;
                    return message.Fragment(text.Length > 0 ? text : ModStrings.Blank);
                case ModInputKind.TextCancel:
                    _field = null;
                    return message.Fragment(ModStrings.EditCancelled);
            }
            return null;
        }

        private static string CharName(char c) {
            return c == ' ' ? ModStrings.Space : c.ToString();
        }
    }

    /// <summary>
    /// Input for <see cref="TextEntry"/>: while it is active it claims every frame (so no key leaks to
    /// the game or the other drainers) and turns the typed key into an edit action.
    /// </summary>
    public sealed class TextEntryInputDrainer : InputDrainer {
        public static readonly TextEntryInputDrainer Instance = new TextEntryInputDrainer();

        public override bool Claim(bool suppressWhileHeld) {
            if (!TextEntry.Active) {
                return false;
            }
            ModInputAction? action = InputKeys.TextEdit();
            if (action.HasValue) {
                InputQueue.Enqueue(this, action.Value);
            }
            return true;
        }

        public override void Realize(ModInputAction action, PrismSpeech speech) {
            speech.Speak(TextEntry.Apply(action));
        }
    }
}
