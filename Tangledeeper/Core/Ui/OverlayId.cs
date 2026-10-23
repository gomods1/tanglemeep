namespace Tangledeeper.Ui {
    /// <summary>
    /// Identifies a logical overlay. A mod-side superset of the game's menus: the first
    /// block mirrors Tangledeep's own UIs (so a handler can claim "I am the inventory");
    /// the second block is for mod-only UIs the game has no widget for. The dispatcher
    /// keys its per-overlay focus cache by this enum — one slot per id means one live
    /// instance per id, which is what preserves focus across ticks.
    ///
    /// Only the ids needed now are defined; extend as overlays are written. Keep this the
    /// single source of cache identity (do not invent ad-hoc string ids elsewhere).
    /// </summary>
    public enum OverlayId {
        // The bottom-of-stack reader for any game screen without a dedicated overlay: follows the
        // game's own focus (no input capture) and speaks the focused control.
        Fallback,

        // Game menus (mirror Tangledeep). Add as their overlays are implemented.
        TitleMenu,
        SaveSlot,
        // The new-game flow, one id per screen so each overlay has its own focus cache that
        // resets cleanly when the player moves between screens.
        JobGrid,
        FeatSelect,
        NameEntry,
        BeginScreen,
        TitleDialog,
        Dialog,
        Inventory,
        Equipment,
        Skills,
        CharacterSheet,
        Shop,
        Options,
        // The journal (Alt+Q, the game's RUMORS window): a single overlay covering all four of its
        // tabs — recipes, rumors/quests, combat log, monsterpedia — switched by a tab bar.
        Journal,
        // The town cooking station (the game's COOKING window): place ingredients + a seasoning in
        // the pan and cook.
        Cooking,
        // The monster corral: the keeper's list of tamed monsters plus its food picker sub-screen
        // (one id, sub-identified so focus resets when moving between list and feeding).
        Corral,
        // The corral breeding screen (pick two monsters, breed).
        CorralBreed,
        // The Item Dreams / Dreamcaster window (the game's "Item World" interface): pick a piece of
        // gear, then an orb, set an optional gold/JP tribute, and enter the dream to enchant it.
        ItemDreams,
        // The frog crafting box (Dawn of Dragons): move items from the bag into the box, then craft.
        Crafting,
        // The casino tables: slots, blackjack and cee-lo.
        Casino,
        // The new-game campaign choice (Legend of Shara): Mirai or Shara.
        CampaignSelect,
        // The end credits crawl.
        Credits,

        // The title screen's installed-mods list (player sprite/balance packs), opened from the title
        // menu's mod row.
        ModBrowser,
        // The title screen's uMyGUI popups: leaderboards, Steam message box, Workshop browser.
        Popup,

        // Mod-only UIs (no game widget) go below here as they are added.

        // The generic cache slot for whatever auxiliary (modal sub-) overlay is currently open — a
        // concrete instance anchored to a parent node, e.g. a "how many?" quantity slider. A single
        // sentinel, not a per-aux-type id: the aux is an actual parameterized instance pushed via
        // IOverlayController.OpenAuxiliary (never registered as a handler), and only one aux is live
        // at a time, so they share this one focus-cache slot.
        Auxiliary,
    }
}
