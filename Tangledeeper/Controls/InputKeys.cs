using UnityEngine;

namespace Tangledeeper.Controls {
    /// <summary>
    /// The keymap: the one place physical keys are read and turned into a <see cref="ModInputAction"/>.
    /// Reads raw <c>UnityEngine.Input</c> — the mod's keys are chosen from those the Default control
    /// layout leaves unbound (this file is the listing), so claiming them shadows no game action. Methods
    /// are grouped by the context that consults each set; a context composes the groups it honors.
    /// </summary>
    internal static class InputKeys {
        /// <summary>Menu navigation: arrows step focus, Enter confirms, K reads the focused
        /// control's detailed info (the game's hover-tooltip equivalent), F toggles favorite, and
        /// Minus toggles trash. Holding Shift turns a direction into a skip — focus jumps as far as
        /// the row/column reaches (home/end). The arrow keys are mirrored on the WAXD cluster
        /// (W/X up/down, A/D left/right) so the whole menu is reachable one-handed. Orthogonal nav
        /// only. Claimed only while an overlay owns input, so these shadow the game's own bindings
        /// (F is also "fire ranged weapon" in free play, K is the gameplay drainer's "read here",
        /// WAXD are game movement) without conflict — different context, and MenuInputDrainer has
        /// priority.</summary>
        public static ModInputAction? MenuNav() {
            bool shift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            if (KeyState.Down(KeyCode.UpArrow) || KeyState.Down(KeyCode.W)) {
                return Nav(shift, 0, 1);
            }
            if (KeyState.Down(KeyCode.DownArrow) || KeyState.Down(KeyCode.X)) {
                return Nav(shift, 0, -1);
            }
            if (KeyState.Down(KeyCode.LeftArrow) || KeyState.Down(KeyCode.A)) {
                return Nav(shift, -1, 0);
            }
            if (KeyState.Down(KeyCode.RightArrow) || KeyState.Down(KeyCode.D)) {
                return Nav(shift, 1, 0);
            }
            if (KeyState.Down(KeyCode.Return) || KeyState.Down(KeyCode.KeypadEnter)) {
                // Ctrl+Enter is the "dangerous"/confirmation-required variant: a node that warns on a
                // plain Enter (e.g. selling a favorited item) proceeds only on this. The screen
                // reader's Ctrl "stop" only silences speech, so the combo is free to claim.
                bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                return ModInputAction.Of(ctrl ? ModInputKind.DangerousConfirm : ModInputKind.Confirm);
            }
            if (KeyState.Down(KeyCode.K)) {
                // Ctrl+K is the second read channel (e.g. the equipment sheet's item comparison);
                // bare K is the primary tooltip read. The screen reader's Ctrl "stop" only silences
                // speech, so the combo is free to claim while we own menu input.
                bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                return ModInputAction.Of(ctrl ? ModInputKind.ReadSecondary : ModInputKind.ReadInfo);
            }
            if (KeyState.Down(KeyCode.F)) {
                return ModInputAction.Of(ModInputKind.MarkFavorite);
            }
            if (KeyState.Down(KeyCode.Minus)) {
                return ModInputAction.Of(ModInputKind.MarkTrash);
            }

            // Number keys 1-8 assign the focused control to that hotbar slot (the skill sheet and
            // inventory use this; other overlays have no handler, so it falls back to re-reading the
            // label). The slot rides in Dx; the bank in Dy — bare digit = bar 1 (0), Ctrl+digit =
            // bar 2 (1), mirroring how the digits fire in play. KeyCode.Alpha1..Alpha8 are
            // consecutive. The screen reader's Ctrl "stop" only silences speech, so the combo is free.
            for (KeyCode k = KeyCode.Alpha1; k <= KeyCode.Alpha8; k++) {
                if (KeyState.Down(k)) {
                    bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                    return new ModInputAction {
                        Kind = ModInputKind.AssignHotbar,
                        Dx = k - KeyCode.Alpha1 + 1,
                        Dy = ctrl ? 1 : 0,
                    };
                }
            }

            return null;
        }

        // A menu direction: a plain step, or a skip-to-edge when Shift is held.
        private static ModInputAction Nav(bool shift, int dx, int dy) {
            return shift ? ModInputAction.MoveToEdge(dx, dy) : ModInputAction.Move(dx, dy);
        }

        /// <summary>
        /// The cancel/back key (Escape) for menu overlays. Consulted by the menu drainer only while an
        /// auxiliary overlay owns input, so on a normal screen Escape still passes through to the game
        /// to close that screen.
        /// </summary>
        public static ModInputAction? MenuCancel() {
            return KeyState.Down(KeyCode.Escape) ? ModInputAction.Of(ModInputKind.Cancel) : (ModInputAction?)null;
        }

        /// <summary>
        /// True while any menu-nav key is held (not just the key-down frame). Lets a context whose
        /// own pump auto-repeats (the title screen) stay suppressed on the repeat frames, so a held
        /// key cannot leak through and double-step focus alongside us.
        /// </summary>
        public static bool AnyMenuNavHeld() {
            return KeyState.Held(KeyCode.UpArrow)
                || KeyState.Held(KeyCode.DownArrow)
                || KeyState.Held(KeyCode.LeftArrow)
                || KeyState.Held(KeyCode.RightArrow)
                || KeyState.Held(KeyCode.W)
                || KeyState.Held(KeyCode.X)
                || KeyState.Held(KeyCode.A)
                || KeyState.Held(KeyCode.D)
                || KeyState.Held(KeyCode.Return)
                || KeyState.Held(KeyCode.KeypadEnter);
        }


        /// <summary>
        /// Text entry (<see cref="Ui.TextEntry"/>), consulted only while an edit is active, when it owns
        /// the whole keyboard: any character the keyboard layout types is typed (accented letters, ñ,
        /// punctuation); Backspace deletes; Right arrow (or End) keeps the existing text to add to it;
        /// Enter accepts; Escape cancels; Tab (or Ctrl+K) reads back the text. The dev server's injected
        /// keys have no layout, so on a frame with nothing typed, letters (Shift = capital), digits,
        /// space, hyphen, apostrophe and period are mapped by key.
        /// </summary>
        public static ModInputAction? TextEdit() {
            bool shift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
            if (KeyState.Down(KeyCode.Return) || KeyState.Down(KeyCode.KeypadEnter)) {
                return ModInputAction.Of(ModInputKind.TextCommit);
            }
            if (KeyState.Down(KeyCode.Escape)) {
                return ModInputAction.Of(ModInputKind.TextCancel);
            }
            if (KeyState.Down(KeyCode.Backspace)) {
                return ModInputAction.Of(ModInputKind.TextBackspace);
            }
            if (KeyState.Down(KeyCode.Tab) || (ctrl && KeyState.Down(KeyCode.K))) {
                return ModInputAction.Of(ModInputKind.TextReadAll);
            }
            if (KeyState.Down(KeyCode.RightArrow) || KeyState.Down(KeyCode.End)) {
                return ModInputAction.Of(ModInputKind.TextKeep);
            }
            if (ctrl) {
                return null;
            }
            string typedText = KeyState.Typed();
            foreach (char typed in typedText) {
                if (!char.IsControl(typed)) {
                    return TextChar(typed);
                }
            }
            // Nothing typed through the layout this frame: a key-by-key reading, for injected keys.
            // Skipped when the layout typed anything (even a lone Backspace or Enter character), so
            // a typed character is never entered twice.
            if (typedText.Length > 0) {
                return null;
            }
            for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++) {
                if (KeyState.Down(k)) {
                    char c = (char)('a' + (k - KeyCode.A));
                    return TextChar(shift ? char.ToUpperInvariant(c) : c);
                }
            }
            for (KeyCode k = KeyCode.Alpha0; k <= KeyCode.Alpha9; k++) {
                if (KeyState.Down(k)) {
                    return TextChar((char)('0' + (k - KeyCode.Alpha0)));
                }
            }
            if (KeyState.Down(KeyCode.Space)) {
                return TextChar(' ');
            }
            if (KeyState.Down(KeyCode.Minus)) {
                return TextChar('-');
            }
            if (KeyState.Down(KeyCode.Quote)) {
                return TextChar('\'');
            }
            if (KeyState.Down(KeyCode.Period)) {
                return TextChar('.');
            }
            return null;
        }

        private static ModInputAction TextChar(char c) {
            return new ModInputAction { Kind = ModInputKind.TextChar, Dx = c };
        }

        /// <summary>
        /// Free-play query hotkeys, the gameplay drainer's set: S reads the player's own tile, Y
        /// status, apostrophe repeat. Cursor reads (K) live with the cursor drainer in
        /// <see cref="CursorKeys"/>; the hotbar keys live in <see cref="Hotbar"/>, claimed by a
        /// top-priority drainer so they work inside menus too.
        /// </summary>
        public static ModInputAction? Query() {
            if (KeyState.Down(KeyCode.S)) {
                return ModInputAction.Of(ModInputKind.ReadHere);
            }
            // N auto-explores (walk to the nearest unexplored edge until something new appears). The
            // game binds nothing to N.
            if (KeyState.Down(KeyCode.N)) {
                return ModInputAction.Of(ModInputKind.Explore);
            }
            // The Y family. Bare Y reads the hero's own status; the modified combos drive the
            // current-ally selection: Ctrl+Y next, Ctrl+Shift+Y previous, Shift+Y repeats the
            // current ally's status, Alt+Y opens its command menu. Y is mod-claimed (the game binds
            // nothing to it), and Ctrl only doubles as the screen reader's stop key — fine here, as
            // with Ctrl+H. Any other Y combo falls through to the game.
            if (KeyState.Down(KeyCode.Y)) {
                bool yCtrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                bool yAlt = KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt);
                bool yShift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
                if (!yCtrl && !yAlt && !yShift) {
                    return ModInputAction.Of(ModInputKind.ReadStatus);
                }
                if (yCtrl && yShift && !yAlt) {
                    return ModInputAction.Of(ModInputKind.CycleAllyPrev);
                }
                if (yCtrl && !yShift && !yAlt) {
                    return ModInputAction.Of(ModInputKind.CycleAllyNext);
                }
                if (yShift && !yCtrl && !yAlt) {
                    return ModInputAction.Of(ModInputKind.ReadActiveAlly);
                }
                if (yAlt && !yCtrl && !yShift) {
                    return ModInputAction.Of(ModInputKind.OpenActiveAllyMenu);
                }
            }
            // The H family of in-sight reads, split by modifier: bare H lists monsters, Ctrl+H lists
            // points of interest (pickups/containers/fountains/altars/stairs), Alt+H lists terrain. The game's H action (Hide UI) is relocated
            // behind Ctrl+Alt+Shift (KeymapPatch), so that one combo still falls through to it; every
            // other H combo is the game's too. Ctrl doubles as the screen reader's stop key, which only
            // silences the prior utterance before ours speaks — fine for Ctrl+H.
            if (KeyState.Down(KeyCode.H)) {
                bool hCtrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                bool hAlt = KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt);
                bool hShift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
                if (!hCtrl && !hAlt && !hShift) {
                    return ModInputAction.Of(ModInputKind.ReadMonsters);
                }
                if (hCtrl && !hAlt && !hShift) {
                    return ModInputAction.Of(ModInputKind.ReadPointsOfInterest);
                }
                if (hAlt && !hCtrl && !hShift) {
                    return ModInputAction.Of(ModInputKind.ReadTerrain);
                }
                // Ctrl+Alt+Shift+H (Hide UI) and any other H combo belong to the game.
            }
            if (KeyState.Down(KeyCode.Quote)) {
                return ModInputAction.Of(ModInputKind.RepeatLast);
            }
            // Shift+semicolon reads the healing flask. Bare semicolon uses it (the game's key); a
            // claimed key skips the game's input that frame, so Shift does not also drink.
            if (KeyState.Down(KeyCode.Semicolon)
                && (KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift))) {
                return ModInputAction.Of(ModInputKind.ReadFlask);
            }

            // Combat-log history: Ctrl+[ steps to the older message, Ctrl+] to the newer. The game
            // binds bare [ ] to cycle-weapons and never with a modifier, so the Ctrl combos shadow
            // nothing; Ctrl is also the screen reader's stop key, which only silences the previous
            // utterance before ours speaks — exactly what we want when stepping the log.
            bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
            if (ctrl && KeyState.Down(KeyCode.LeftBracket)) {
                return ModInputAction.Of(ModInputKind.LogHistoryPrev);
            }
            if (ctrl && KeyState.Down(KeyCode.RightBracket)) {
                return ModInputAction.Of(ModInputKind.LogHistoryNext);
            }

            return null;
        }

        /// <summary>
        /// Targeting target-cycle keys: while aiming a cursor ability, the bare brackets jump the
        /// targeting cursor between valid monster targets — <c>]</c> to the next, <c>[</c> to the
        /// previous. Bare only (Ctrl+brackets stay the combat-log scrollback in <see cref="Query"/>);
        /// the caller claims these only while a cursor targeting session is open, where the game has
        /// disabled the brackets' weapon-swap, so they shadow nothing.
        /// </summary>
        public static ModInputAction? TargetingCycle() {
            bool mod = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl)
                || KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt)
                || KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            if (mod) {
                return null;
            }

            if (KeyState.Down(KeyCode.RightBracket)) {
                return ModInputAction.Of(ModInputKind.CycleTargetNext);
            }
            if (KeyState.Down(KeyCode.LeftBracket)) {
                return ModInputAction.Of(ModInputKind.CycleTargetPrev);
            }

            return null;
        }

        /// <summary>
        /// The hotbar READ keys: backtick speaks bar 1, Ctrl+backtick speaks bar 2 (the bank rides in
        /// Dx, 0 or 1). Claimed by the top-priority <see cref="HotbarInputDrainer"/> so the bars are
        /// readable even while a full-screen overlay owns input (e.g. check a bar before assigning in
        /// the skill sheet). This scheme replaces the game's Ctrl "Cycle Hotbars" — Ctrl is the screen
        /// reader's stop key — whose binding is stripped on load (see KeymapPatch). Firing the bars
        /// (the digits) is the game's own job; see <see cref="HotbarBankTwoFireRequested"/>.
        /// </summary>
        public static ModInputAction? Hotbar() {
            if (KeyState.Down(KeyCode.BackQuote)) {
                bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                return new ModInputAction { Kind = ModInputKind.ReadHotbar, Dx = ctrl ? 1 : 0 };
            }

            return null;
        }

        /// <summary>
        /// True on the frame the player presses Ctrl + a digit 1-8 (and no Alt/Shift) — the "fire bar
        /// 2" gesture. The mod does NOT fire the slot itself: the caller (the in-game input patch)
        /// momentarily forces the active bank to 1 and lets the game's own <c>UpdateInput</c> fire
        /// it, so all the game's firing guards and its log→speech stay intact. The bare digit's
        /// Rewired "Use Hotbar Slot N" binding still fires while Ctrl is held (no-modifier bindings
        /// ignore held modifiers), and the active bank decides which bar it hits. We require Ctrl
        /// alone so future Ctrl+Shift / Ctrl+Alt combos stay free.
        /// </summary>
        public static bool HotbarBankTwoFireRequested() {
            bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
            if (!ctrl) {
                return false;
            }

            bool alt = KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt);
            bool shift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            if (alt || shift) {
                return false;
            }

            for (KeyCode k = KeyCode.Alpha1; k <= KeyCode.Alpha8; k++) {
                if (KeyState.Down(k)) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Navigation-aid hotkeys, the gameplay drainer's set. Each aid sits on an F-key slot
        /// (F1 = index 0 … F4 = 3): <b>Ctrl</b>+Fn toggles it on/off, <b>Shift</b>+Fn fires it once
        /// without moving. The game binds only <i>bare</i> F-keys (F1 help, F2 UI page, F5-F8 weapons)
        /// and never an F-key with a modifier, so claiming the modified combos shadows nothing; a bare
        /// F-key returns null and stays the game's.
        /// </summary>
        public static ModInputAction? NavAids() {
            int index;
            if (KeyState.Down(KeyCode.F1)) {
                index = 0;
            } else if (KeyState.Down(KeyCode.F2)) {
                index = 1;
            } else if (KeyState.Down(KeyCode.F3)) {
                index = 2;
            } else if (KeyState.Down(KeyCode.F4)) {
                index = 3;
            } else {
                return null;
            }

            bool shift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
            if (shift) {
                return new ModInputAction { Kind = ModInputKind.NavAidShift, Dx = index };
            }
            if (ctrl) {
                return new ModInputAction { Kind = ModInputKind.NavAidCtrl, Dx = index };
            }

            return null; // a bare F-key belongs to the game
        }

        /// <summary>
        /// Scanner navigation, the scanner drainer's set — Factorio Access's Page Up/Down family:
        /// plain Page Up/Down step between entries (Factorio's subcategory axis), Ctrl + Page Up/Down
        /// step between categories. Home points the exploration cursor at the selected feature (its
        /// readout follows); Shift + Home examines the selected feature (its full tooltip); Alt + Home
        /// toggles auto-jump (navigation then points the cursor as you go, cues only). End rescans —
        /// re-snapshots the list. Shift + Page Up/Down is Factorio's instance axis, which we have not
        /// built yet, so we leave it unclaimed (pass through) for now rather than swallow it. The game
        /// binds Page Up/Down only to in-list paging and leaves Home/End unbound, so claiming them
        /// shadows nothing in free play. Modeless: the scanner keeps its selection between presses.
        /// </summary>
        public static ModInputAction? ScannerNav() {
            if (KeyState.Down(KeyCode.Home)) {
                bool altHome = KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt);
                bool shiftHome = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
                bool ctrlHome = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                if (altHome) {
                    return ModInputAction.Of(ModInputKind.ScanAutoJumpToggle);
                }
                if (ctrlHome) {
                    return ModInputAction.Of(ModInputKind.ScanWalk);
                }
                if (shiftHome) {
                    return ModInputAction.Of(ModInputKind.ScanExamine);
                }
                return ModInputAction.Of(ModInputKind.ScanGoto);
            }
            if (KeyState.Down(KeyCode.End)) {
                return ModInputAction.Of(ModInputKind.ScanRescan);
            }

            bool up = KeyState.Down(KeyCode.PageUp);
            bool down = KeyState.Down(KeyCode.PageDown);
            if (!up && !down) {
                return null;
            }

            // Shift is reserved for the future instance axis — leave it to the game until we build it.
            if (KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift)) {
                return null;
            }

            bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
            if (ctrl) {
                return ModInputAction.Of(up ? ModInputKind.ScanPrevCategory : ModInputKind.ScanNextCategory);
            }

            return ModInputAction.Of(up ? ModInputKind.ScanPrevEntry : ModInputKind.ScanNextEntry);
        }

        /// <summary>
        /// Exploration cursor control, consulted every frame (the cursor is always live). The
        /// speculation ring around K steps the cursor 8-way (+x east, +y north):
        /// <c>u i o / j l / m , .</c> map to NW N NE / W E / SW S SE. Holding Shift turns a ring key
        /// into a skip (jump to the next terrain/shape change or occupant). K reads the cursor's tile
        /// (short form); Shift+K examines it in full (the game's tooltip, including hazard effects);
        /// Alt+K toggles follow mode; Ctrl+K returns the cursor to the hero; Alt+Shift+K challenges
        /// the creature there (see <see cref="ModInputKind.CursorChallenge"/>). These keys are all
        /// unbound in the forced Default game layout, so claiming them shadows nothing.
        /// </summary>
        public static ModInputAction? CursorKeys() {
            bool shift = KeyState.Held(KeyCode.LeftShift) || KeyState.Held(KeyCode.RightShift);
            if (KeyState.Down(KeyCode.K)) {
                bool alt = KeyState.Held(KeyCode.LeftAlt) || KeyState.Held(KeyCode.RightAlt);
                bool ctrl = KeyState.Held(KeyCode.LeftControl) || KeyState.Held(KeyCode.RightControl);
                if (alt && shift && !ctrl) {
                    return ModInputAction.Of(ModInputKind.CursorChallenge);
                }
                if (alt) {
                    return ModInputAction.Of(ModInputKind.CursorFollowToggle);
                }
                if (ctrl && shift) {
                    return ModInputAction.Of(ModInputKind.CursorWalk);
                }
                if (ctrl) {
                    return ModInputAction.Of(ModInputKind.CursorRecenter);
                }
                if (shift) {
                    return ModInputAction.Of(ModInputKind.CursorExamine);
                }
                return ModInputAction.Of(ModInputKind.CursorRead);
            }

            if (KeyState.Down(KeyCode.U)) {
                return Ring(shift, -1, 1);   // NW
            }
            if (KeyState.Down(KeyCode.I)) {
                return Ring(shift, 0, 1);    // N
            }
            if (KeyState.Down(KeyCode.O)) {
                return Ring(shift, 1, 1);    // NE
            }
            if (KeyState.Down(KeyCode.J)) {
                return Ring(shift, -1, 0);   // W
            }
            if (KeyState.Down(KeyCode.L)) {
                return Ring(shift, 1, 0);    // E
            }
            if (KeyState.Down(KeyCode.M)) {
                return Ring(shift, -1, -1);  // SW
            }
            if (KeyState.Down(KeyCode.Comma)) {
                return Ring(shift, 0, -1);   // S
            }
            if (KeyState.Down(KeyCode.Period)) {
                return Ring(shift, 1, -1);   // SE
            }

            return null;
        }

        // A ring key: a plain step, or a skip when Shift is held.
        private static ModInputAction Ring(bool shift, int dx, int dy) {
            return shift
                ? new ModInputAction { Kind = ModInputKind.CursorSkip, Dx = dx, Dy = dy }
                : ModInputAction.Move(dx, dy);
        }
    }
}
