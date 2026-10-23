using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The character-creation name-entry screen (NAMEINPUT, while still deciding on the name).
    /// The focused text field and the buttons are not a navigable UIObject graph, so we model it
    /// as an owned vertical menu: Name (reads the current field value; Enter types a custom one via
    /// <see cref="TextEntry"/>), Random name (rolls a new one and reads it), Confirm name (commits →
    /// the begin screen). Owns input via the title hook.
    /// </summary>
    internal sealed class NameEntryOverlay : IUiOverlay {
        public OverlayId Id => OverlayId.NameEntry;

        public OverlayResult Handler() {
            bool onTitle = GameMasterScript.gmsSingleton != null
                && GameMasterScript.gmsSingleton.titleScreenGMS;
            return onTitle
                && TitleScreenScript.CreateStage == CreationStages.NAMEINPUT
                && CharCreation.NameEntryScreenState == ENameEntryScreenState.deciding_on_name
                ? OverlayResult.Active(this)
                : OverlayResult.Inactive;
        }

        public void Build(IOverlayBuilder builder) {
            string name = NameValue();
            // Enter on the name starts typing a custom one (TextEntry owns the keyboard until Enter
            // accepts into the game's own name field, or Escape cancels).
            builder.AddClickable(
                ControlId.Structural("name"),
                ctx => ctx.Message.Fragment(ModStrings.NameBox(name)),
                (ctx, mods) => TextEntry.Begin(CharCreation.nameInputTextBox, ModStrings.NameField, ctx.Message)
            );
            builder.AddClickable(
                ControlId.Structural("random"),
                ctx => ctx.Message.Fragment(ModStrings.RandomName),
                (ctx, mods) => {
                    CharCreation.singleton?.GenerateRandomNameAndFillField();
                    ctx.Message.Fragment(ModStrings.RandomName);
                    string fresh = NameValue();
                    if (fresh != null) {
                        ctx.Message.Fragment(fresh);
                    }
                }
            );
            builder.AddClickable(
                ControlId.Structural("confirm"),
                ctx => ctx.Message.Fragment(ModStrings.ConfirmName),
                (ctx, mods) => CharCreation.singleton?.OnNameEntryBoxConfirm()
            );
            builder.CaptureInput();
        }

        private static string NameValue() {
            return CharCreation.nameInputTextBox != null
                ? GameLabelReader.Clean(CharCreation.nameInputTextBox.text)
                : null;
        }
    }
}
