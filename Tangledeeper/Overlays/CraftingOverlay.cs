using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;
using Tangledeeper.Ui.Graph;
using Tangledeeper.Util;

namespace Tangledeeper.Overlays {
    /// <summary>
    /// The frog crafting box (Dawn of Dragons, <c>CraftingScreen</c>, the game's
    /// <c>UITabs.CRAFTING</c> full-screen UI opened from the crafter's conversation). The game shows
    /// two item columns — your bag and the box — and a craft button: move items into the box, press
    /// craft, and any recipe the box's contents satisfy is made (there is no preview, same as the
    /// sighted UI).
    ///
    /// <para>Re-presented as one owned vertical list, built fresh every tick: the screen's title, the
    /// bag's heading then one line per item (confirm puts one into the box), the box's heading then
    /// its items (confirm takes one back), then craft and exit. Every label is the game's own string.
    /// Lists come from the screen's own filter (<c>CreateItemListFromInventoryOfThisTypeThatMatchesFilters</c>)
    /// so they hold exactly what the sighted columns hold.</para>
    /// </summary>
    internal sealed class CraftingOverlay : IUiOverlay {
        // The craft handler is private; it is the same method the craft button's click runs.
        private static readonly MethodInfo TryCraftItems =
            AccessTools.Method(typeof(CraftingScreen), "TryCraftItems");

        public OverlayId Id => OverlayId.Crafting;

        public OverlayResult Handler() {
            if (UIManagerScript.dialogBoxOpen) {
                return OverlayResult.Inactive;
            }

            return Screen() != null ? OverlayResult.Active(this) : OverlayResult.Inactive;
        }

        private static CraftingScreen Screen() {
            UIManagerScript ums = UIManagerScript.singletonUIMS;
            if (ums == null || !(ums.currentFullScreenUI is CraftingScreen screen)) {
                return null;
            }

            return screen.gameObject.activeInHierarchy ? screen : null;
        }

        public void Build(IOverlayBuilder builder) {
            builder.CaptureInput();

            CraftingScreen screen = Screen();
            NPC box = DLCManager.FindCraftingBoxNPC();
            if (screen == null || box == null || GameMasterScript.heroPCActor == null) {
                return;
            }

            builder.AddLabel(
                ControlId.Structural("craft:header"),
                ctx => ctx.Message.Fragment(GameString("exp_ui_craftheader"))
            );

            List<ISelectableUIObject> bag =
                screen.CreateItemListFromInventoryOfThisTypeThatMatchesFilters<Item>(GameMasterScript.heroPCActor.myInventory);
            List<ISelectableUIObject> inBox =
                screen.CreateItemListFromInventoryOfThisTypeThatMatchesFilters<Item>(box.myInventory, ignoreSearchBar: true);

            AddColumn(builder, screen, "bag", "exp_ui_playeritemheader", bag, item => {
                box.myInventory.AddItemRemoveFromPrevCollection(item, stackItems: true, 1);
                return ModStrings.PutInBox;
            });
            AddColumn(builder, screen, "box", "exp_ui_boxitemheader", inBox, item => {
                GameMasterScript.heroPCActor.myInventory.AddItemRemoveFromPrevCollection(item, stackItems: true, 1);
                return ModStrings.TakenFromBox;
            });

            builder.AddClickable(
                ControlId.Structural("craft:craft"),
                ctx => ctx.Message.Fragment(GameString("exp_ui_craftitems")),
                (ctx, mods) => Craft(ctx, screen, box)
            );
            builder.AddClickable(
                ControlId.Structural("craft:exit"),
                ctx => ctx.Message.Fragment(GameString("misc_button_exit_normalcase")),
                (ctx, mods) => UIManagerScript.TryCloseFullScreenUI()
            );
        }

        /// <summary>A heading line, then one line per item; confirm moves one of that item across and
        /// says where it went.</summary>
        private static void AddColumn(
            IOverlayBuilder builder,
            CraftingScreen screen,
            string key,
            string headerRef,
            List<ISelectableUIObject> items,
            System.Func<Item, string> move
        ) {
            int count = 0;
            foreach (ISelectableUIObject selectable in items) {
                if (selectable is Item) {
                    count++;
                }
            }

            int shown = count;
            builder.AddLabel(
                ControlId.Structural("craft:" + key + ":header"),
                ctx => {
                    ctx.Message.Fragment(GameString(headerRef));
                    ctx.Message.ListItem(shown == 0 ? ModStrings.None : ModStrings.ItemCount(shown));
                }
            );

            foreach (ISelectableUIObject selectable in items) {
                if (!(selectable is Item item)) {
                    continue;
                }

                builder.AddItem(
                    ControlId.Structural("craft:" + key + ":" + item.actorUniqueID),
                    new NodeVtable {
                        Label = ctx => {
                            ctx.Message.Fragment(GameLabelReader.Clean(item.displayName));
                            ctx.Message.PushQuantity(item.GetQuantity());
                        },
                        OnClick = (ctx, mods) => {
                            string name = GameLabelReader.Clean(item.displayName);
                            string where = move(item);
                            screen.UpdateContent();
                            UIManagerScript.PlayCursorSound("Select");
                            ctx.Message.Fragment(name).Fragment(where);
                        },
                        // Same "inspected" side effect as the inventory: only on an explicit read.
                        OnReadInfo = ctx =>
                            ctx.Message.Fragment(GameLabelReader.Clean(item.GetInformationForTooltip())),
                    }
                );
            }
        }

        /// <summary>Run the game's own craft. On success the game logs each crafted item (spoken via
        /// the game log) and empties the box; on a miss it only plays its error sound, so we say so.</summary>
        private static void Craft(OverlayCtx ctx, CraftingScreen screen, NPC box) {
            if (box.myInventory.GetInventory().Count == 0) {
                UIManagerScript.PlayCursorSound("Error");
                ctx.Message.Fragment(ModStrings.BoxEmpty);
                return;
            }

            if (TryCraftItems == null) {
                Log.Error("CraftingScreen.TryCraftItems not found; crafting unavailable");
                return;
            }

            TryCraftItems.Invoke(screen, new object[] {
                new[] { 0 },
                Switch_InvItemButton.ELastInputSource.keyboard_or_gamepad,
            });

            if (box.myInventory.GetInventory().Count > 0) {
                ctx.Message.Fragment(ModStrings.NoRecipeMatches);
            }
        }

        private static string GameString(string refName) {
            return GameLabelReader.Clean(StringManager.GetString(refName));
        }
    }
}
