using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Tangledeeper.Speech {
    /// <summary>
    /// The single home for <b>mod-authored</b> spoken strings — the words we put in a player's ear
    /// that the game does not provide (status adjectives, our own labels, composed phrases). Game
    /// text is still spoken verbatim through <c>StringManager</c> / the game's description builders;
    /// this is only for the connective and descriptive language we add around it.
    ///
    /// <para>Every phrase speaks in the game's current language (<see cref="Language"/>). The English
    /// text lives here, beside each member; each other language is a table in its own file
    /// (<c>ModStrings.Es.cs</c>, …) keyed by member name, and a phrase missing from a table falls back
    /// to English. Fixed words are properties built with <see cref="T"/>; composed phrases are methods
    /// whose English template (<c>{0}</c>-style placeholders) goes through <see cref="F"/>, so a
    /// translation can reorder the pieces. A phrase that needs a singular form takes a second key,
    /// the member name plus <c>_one</c>. BCL-only, so it lives under <c>Core/</c> and is unit-tested;
    /// the tests check every table against the members.</para>
    ///
    /// <para>Spoken units that recur across screens (e.g. <see cref="Jp"/>) live at the top; per-screen
    /// blocks follow. Keep the "JP" abbreviation, not "job points" — it matches the game's own UI and
    /// reads correctly.</para>
    /// </summary>
    internal static partial class ModStrings {
        // --- Language ----------------------------------------------------------------------------

        private static string _language = "en_us";

        /// <summary>The language phrases speak in: an <c>EGameLanguage</c> member name
        /// (<c>en_us</c>, <c>es_spain</c>, …). The plugin keeps it in step with the game's.</summary>
        public static string Language {
            get { return LanguageOverride ?? _language; }
            set { _language = value; }
        }

        /// <summary>Test hook: a per-thread language, so a test can speak another language without
        /// changing it for tests running in parallel. Never set outside tests.</summary>
        [System.ThreadStatic]
        internal static string LanguageOverride;

        /// <summary>Test hook: when set, every phrase looked up on this thread is recorded here, key
        /// to its English text or template.</summary>
        [System.ThreadStatic]
        internal static Dictionary<string, string> KeysSeen;

        /// <summary>The translation table for a language, or null for English (and for any language
        /// without one). Tables are looked up when a phrase is spoken, never cached, so a language
        /// switch is heard on the next phrase.</summary>
        internal static Dictionary<string, string> Table(string language) {
            switch (language) {
                case "es_spain":
                    return Spanish;
                case "de_germany":
                    return German;
                case "jp_japan":
                    return Japanese;
                case "zh_cn":
                    return Chinese;
                default:
                    return null;
            }
        }

        // A fixed phrase: the current language's text for this member, else the English.
        private static string T(string english, [CallerMemberName] string key = null) {
            return Lookup(key, english) ?? english;
        }

        // A composed phrase: the current language's template for this key (else the English one),
        // with the pieces filled in.
        private static string F(string key, string englishTemplate, params object[] args) {
            return string.Format(CultureInfo.InvariantCulture, Lookup(key, englishTemplate) ?? englishTemplate, args);
        }

        private static string Lookup(string key, string english) {
            if (KeysSeen != null) {
                KeysSeen[key] = english;
            }
            Dictionary<string, string> table = Table(Language);
            string text;
            return table != null && table.TryGetValue(key, out text) ? text : null;
        }

        // --- Shared units ----------------------------------------------------------------------

        /// <summary>A job-points amount, e.g. "250 JP". The one home for how JP reads.</summary>
        public static string Jp(int amount) {
            return F(nameof(Jp), "{0} JP", amount);
        }

        /// <summary>A fraction, e.g. "5 of 20" — health bars, "item 1 of 4".</summary>
        public static string Fraction(int numerator, int denominator) {
            return F(nameof(Fraction), "{0} of {1}", numerator, denominator);
        }

        // --- Directions and the shape of the map ------------------------------------------------

        /// <summary>A zero offset: the thing is on your own tile.</summary>
        public static string Here => T("here");

        // Screen-relative offset components, e.g. "3 right", joined as "3 right, 2 up".
        public static string OffsetRight(int n) {
            return F(nameof(OffsetRight), "{0} right", n);
        }

        public static string OffsetLeft(int n) {
            return F(nameof(OffsetLeft), "{0} left", n);
        }

        public static string OffsetUp(int n) {
            return F(nameof(OffsetUp), "{0} up", n);
        }

        public static string OffsetDown(int n) {
            return F(nameof(OffsetDown), "{0} down", n);
        }

        // The eight compass headings.
        public static string North => T("north");
        public static string Northeast => T("northeast");
        public static string East => T("east");
        public static string Southeast => T("southeast");
        public static string South => T("south");
        public static string Southwest => T("southwest");
        public static string West => T("west");
        public static string Northwest => T("northwest");

        // A tile's wall shape: a name, or a heading plus a shape word ("north alcove").
        public static string NoExits => T("no exits");
        public static string VerticalHallway => T("vertical hallway");
        public static string HorizontalHallway => T("horizontal hallway");

        public static string ShapeSide(string heading) {
            return F(nameof(ShapeSide), "{0} side", heading);
        }

        public static string ShapeNiche(string heading) {
            return F(nameof(ShapeNiche), "{0} niche", heading);
        }

        public static string ShapeCorner(string heading) {
            return F(nameof(ShapeCorner), "{0} corner", heading);
        }

        public static string ShapeAlcove(string heading) {
            return F(nameof(ShapeAlcove), "{0} alcove", heading);
        }

        public static string ShapeDeadEnd(string heading) {
            return F(nameof(ShapeDeadEnd), "{0} dead end", heading);
        }

        /// <summary>An irregular tile's walls, e.g. "wall to the north, east".</summary>
        public static string WallsTo(string headings) {
            return F(nameof(WallsTo), "wall to the {0}", headings);
        }

        /// <summary>A tile at the edge of what the hero can see clearly (fogged), and its opposite.</summary>
        public static string Blurred => T("blurred");
        public static string Clear => T("clear");

        /// <summary>The startup line's last word, after the mod's name and version.</summary>
        public static string Ready => T("ready.");

        // --- Hotbar ----------------------------------------------------------------------------

        public static string HotbarEmpty => T("empty");
        public static string HotbarUnavailable => T("unavailable");

        /// <summary>Where an ability is bound, e.g. "on hotbar 2 slot 3".</summary>
        public static string OnHotbar(int page, int slot) {
            return F(nameof(OnHotbar), "on hotbar {0} slot {1}", page, slot);
        }

        /// <summary>Confirmation verb when an ability is bound, e.g. "Fireball assigned on hotbar 1 slot 3".</summary>
        public static string Assigned => T("assigned");

        /// <summary>Spoken when the player tries to hotbar an item that cannot go on a bar (only
        /// consumables can — valuables, gear, etc. cannot).</summary>
        public static string CantHotbar => T("can't put that on the hotbar");

        // --- Skill sheet: header / modes -------------------------------------------------------

        public static string SkillsHeader => T("Skills");
        public static string LearnMode => T("learn abilities");
        public static string SlotMode => T("slot abilities");
        public static string ModeLearning => T("learning abilities");
        public static string ModeSlotting => T("slotting abilities");
        public static string Selected => T("selected");

        // --- Skill sheet: ability status -------------------------------------------------------

        public static string Learned => T("learned");
        public static string Mastered => T("mastered");
        public static string NotEnough => T("not enough");
        public static string Repeatable => T("repeatable");
        public static string ToggledOn => T("toggled on");

        /// <summary>Cost to learn an ability, e.g. "costs 75 JP".</summary>
        public static string Costs(int jp) {
            return F(nameof(Costs), "costs {0}", Jp(jp));
        }

        /// <summary>Cost to master an owned ability, e.g. "can master for 150 JP".</summary>
        public static string CanMasterFor(int jp) {
            return F(nameof(CanMasterFor), "can master for {0}", Jp(jp));
        }

        // --- Skill sheet: row labels -----------------------------------------------------------

        /// <summary>The first cell of the abilities row, naming what the rest of the row holds.</summary>
        public static string LearnAbilityRow => T("learn ability");

        // --- Skill sheet: innate bonuses -------------------------------------------------------

        public static string InnateBonuses => T("innate job bonuses");

        /// <summary>Prefix for a passive tier whose JP / mastery requirement is not yet met.</summary>
        public static string Locked => T("locked");

        // --- Skill sheet: learn results --------------------------------------------------------

        public static string AlreadyLearned => T("already learned");
        public static string NotEnoughJp => T("not enough JP");
        public static string CantLearn => T("can't learn that");

        /// <summary>JP left after a purchase, e.g. "175 JP remaining".</summary>
        public static string JpRemaining(int jp) {
            return F(nameof(JpRemaining), "{0} remaining", Jp(jp));
        }

        // --- Skill sheet: slot mode ------------------------------------------------------------

        public static string EquippedRow => T("equipped abilities");
        public static string EquippablePassivesRow => T("equippable passives");
        public static string AlwaysOnPassivesRow => T("always-on passives");
        public static string None => T("none");
        public static string Equipped => T("equipped");
        public static string AlwaysOn => T("always on");
        public static string Unlearned => T("unlearned");
        public static string Unequipped => T("unequipped");
        public static string NoFreePassiveSlots => T("no free passive slots");
        public static string CantChangeHere => T("can't change skills here");
        public static string CantUseFromHere => T("can't use abilities from here");
        public static string LearnInLearnTab => T("learn it in the learn tab");

        /// <summary>The passive-slot budget, e.g. "2 of 4 used".</summary>
        public static string PassiveSlotsUsed(int used) {
            return F(nameof(PassiveSlotsUsed), "{0} of 4 used", used);
        }

        /// <summary>An active-ability row, named for the job it came from, e.g. "Brigand abilities".</summary>
        public static string JobAbilitiesRow(string jobName) {
            return F(nameof(JobAbilitiesRow), "{0} abilities", jobName);
        }

        /// <summary>Active abilities not tied to a real job — chiefly weapon masteries, learned from the
        /// pseudo-job GENERIC. Grouped under one catch-all row.</summary>
        public static string OtherAbilitiesRow => T("other abilities");

        /// <summary>The show-unlearned toggle's label, reflecting its state.</summary>
        public static string ShowUnlearned(bool on) {
            return F(nameof(ShowUnlearned), "show unlearned abilities, {0}", on ? On : Off);
        }

        // --- Equipment sheet -------------------------------------------------------------------

        // Row anchors (the first cell of each row, naming what the row holds).
        public static string EquippedGearRow => T("equipped gear");
        public static string GearBonusesRow => T("gear bonuses");
        public static string CategoryRow => T("category");
        public static string FilterRow => T("filter");
        public static string SortRow => T("sort");
        public static string ItemsRow => T("items");

        // Equipped-slot state words.
        public static string EmptySlot => T("empty");
        public static string ActiveWeapon => T("active");
        public static string On => T("on");
        public static string Off => T("off");

        // Equipped-slot names. The four weapon-hotbar slots and the two accessory slots are numbered.
        public static string WeaponSlot(int n) {
            return F(nameof(WeaponSlot), "weapon {0}", n);
        }

        // Spoken when the player switches the active weapon-hotbar slot, after the weapon name
        // (e.g. "sword slot 2"). The trailing number is the 1-based hotbar slot.
        public static string SwitchedWeaponSlot(int n) {
            return F(nameof(SwitchedWeaponSlot), "slot {0}", n);
        }

        // The unarmed / default-fists weapon, when the newly active slot holds no real weapon.
        public static string UnarmedWeapon => T("fists");

        public static string OffhandSlot => T("offhand");
        public static string ArmorSlot => T("armor");

        public static string AccessorySlot(int n) {
            return F(nameof(AccessorySlot), "accessory {0}", n);
        }

        public static string EmblemSlot => T("emblem");

        // Item-row action verbs.
        public static string EquipAction => T("equip");
        public static string EquipOffhandAction => T("equip offhand");

        public static string EquipWeaponSlotAction(int n) {
            return F(nameof(EquipWeaponSlotAction), "equip to weapon {0}", n);
        }

        public static string EquipAccessoryAction(int n) {
            return F(nameof(EquipAccessoryAction), "equip accessory {0}", n);
        }

        public static string PairAction => T("pair with main hand");
        public static string UnpairAction => T("unpair from main hand");
        public static string DropAction => T("drop");

        // Item-row action results.
        public static string Paired => T("paired");
        public static string Unpaired => T("unpaired");
        public static string CantEquip => T("can't equip that");
        public static string CantDrop => T("can't drop that");
        public static string Dropped => T("dropped");
        public static string Favorited => T("favorited");
        public static string NoLongerFavorite => T("no longer favorite");
        public static string MarkedTrash => T("marked as trash");
        public static string NoLongerTrash => T("no longer trash");

        // Comparison (Ctrl+K) on an item, against the gear it would replace.
        public static string NothingToCompare => T("nothing equipped to compare");
        public static string NoDifference => T("no change");

        /// <summary>Prefix for an item comparison, e.g. "compared to Iron Sword".</summary>
        public static string ComparedTo(string equippedName) {
            return F(nameof(ComparedTo), "compared to {0}", equippedName);
        }

        // --- Dialogs ---------------------------------------------------------------------------

        /// <summary>The slider value control's label, e.g. "amount 50". Left/right adjust it.</summary>
        public static string SliderAmount(int value) {
            return F(nameof(SliderAmount), "amount {0}", value);
        }

        /// <summary>The free-text entry control's label (Enter on it starts typing).</summary>
        public static string TextBox => T("text box");

        /// <summary>Spoken when a text box is not available to edit right now.</summary>
        public static string TextBoxUnsupported => T("text box not available");

        // --- Text entry (typing into a game text box) -----------------------------------------

        public static string Editing => T("editing");
        public static string Blank => T("blank");
        public static string Space => T("space");
        public static string Deleted => T("deleted");
        public static string Cleared => T("cleared");
        public static string EndOfText => T("end of text");
        public static string TextFull => T("full");
        public static string EditCancelled => T("cancelled");
        public static string NameField => T("name");
        public static string WorldSeed => T("world seed");

        /// <summary>Spoken once when typing starts.</summary>
        public static string TextEntryHint =>
            T("type to replace, right arrow to add to it instead, Enter to accept, Escape to cancel, Tab to read back");

        /// <summary>The dialog portrait/illustration control's label (no description yet).</summary>
        public static string Image => T("image");

        // --- Inventory (Alt+1) ----------------------------------------------------------------------

        public static string InventoryHeader => T("Inventory");

        /// <summary>The item search box on the inventory, equipment, shop and Item Dreams screens.</summary>
        public static string Search => T("search");
        public static string NoItems => T("No items");
        public static string Reversed => T("reversed");

        public static string SortBy(string what) {
            return F(nameof(SortBy), "sort by {0}", what);
        }

        public static string SortedBy(string what) {
            return F(nameof(SortedBy), "sorted by {0}", what);
        }

        // What the inventory sorts by.
        public static string SortName => T("name");
        public static string SortRarity => T("rarity");
        public static string SortValue => T("value");
        public static string SortType => T("type");
        public static string SortRank => T("rank");
        public static string SortCategory => T("category");

        // Item-row actions and marks.
        public static string EatAction => T("eat");
        public static string UseAction => T("use");
        public static string FavoriteAction => T("favorite");
        public static string UnfavoriteAction => T("unfavorite");
        public static string TrashAction => T("trash");
        public static string UntrashAction => T("untrash");
        public static string FavoriteMark => T("favorite");
        public static string TrashMark => T("trash");
        public static string NewMark => T("new");

        // Item-row results.
        public static string TooFullToEat => T("too full to eat");
        public static string CantUse => T("can't use that");
        public static string CantDropPartOfStack => T("can't drop part of a stack yet");

        // --- Shop ------------------------------------------------------------------------------

        // Sort buttons (the shop offers only these two).
        public static string SortByType => T("sort by type");
        public static string SortByValue => T("sort by value");

        /// <summary>The buy-screen header anchor, e.g. "buying from Katie Twinkles".</summary>
        public static string ShopBuying(string merchant) {
            return F(nameof(ShopBuying), "buying from {0}", merchant);
        }

        /// <summary>The sell-screen header anchor, e.g. "selling to Katie Twinkles".</summary>
        public static string ShopSelling(string merchant) {
            return F(nameof(ShopSelling), "selling to {0}", merchant);
        }

        /// <summary>A gold amount for prices and money, e.g. "50 gold".</summary>
        public static string Gold(int amount) {
            return F(nameof(Gold), "{0} gold", amount);
        }

        /// <summary>How many of an item the hero already owns, e.g. "you own 2".</summary>
        public static string Owned(int count) {
            return F(nameof(Owned), "you own {0}", count);
        }

        /// <summary>The item count in the header, e.g. "13 items".</summary>
        public static string ItemCount(int count) {
            return count == 1 ? F(nameof(ItemCount) + "_one", "{0} item", count) : F(nameof(ItemCount), "{0} items", count);
        }

        /// <summary>Spoken on a buy the hero cannot afford.</summary>
        public static string TooExpensive => T("too expensive");

        /// <summary>Spoken when there is no equipment to compare a shop item against.</summary>
        public static string NothingToCompareShop => T("nothing to compare");

        /// <summary>The favorited-item sell guard: a plain Enter warns, Ctrl+Enter proceeds.</summary>
        public static string FavoriteSellConfirm => T("favorited item, press control enter to confirm");

        // --- Quantity prompt (auxiliary overlay) -----------------------------------------------

        /// <summary>The quantity slider's label, e.g. "how many? 5".</summary>
        public static string HowMany(int count) {
            return F(nameof(HowMany), "how many? {0}", count);
        }

        /// <summary>The shop header's fallback when the merchant has no name.</summary>
        public static string Shop => T("shop");

        // --- Character creation (name entry and the begin screen) ---------------------------------

        /// <summary>The name box, e.g. "Name, Mirai".</summary>
        public static string NameBox(string name) {
            return F(nameof(NameBox), "Name, {0}", name ?? Blank);
        }

        public static string RandomName => T("Random name");
        public static string ConfirmName => T("Confirm name");
        public static string BeginGame => T("Begin game");
        public static string GoBack => T("Go back");

        /// <summary>The world seed box, e.g. "World seed, random" when left empty.</summary>
        public static string WorldSeedBox(string seed) {
            return F(nameof(WorldSeedBox), "World seed, {0}", seed ?? RandomSeed);
        }

        public static string RandomSeed => T("random");

        /// <summary>A toggled-on choice, e.g. a picked feat: "selected, Gourmand. …".</summary>
        public static string SelectedItem(string text) {
            return F(nameof(SelectedItem), "selected, {0}", text);
        }

        // --- Character sheet -------------------------------------------------------------------

        // Section anchors for the flattened character sheet.
        public static string CharSheetCore => T("core stats");
        public static string CharSheetElements => T("elements and defense");
        public static string CharSheetStatusEffects => T("status effects");
        public static string CharSheetAdventure => T("adventure");
        public static string CharSheetFeats => T("feats");

        /// <summary>Job and level for the header, e.g. "Brigand level 2".</summary>
        public static string JobLevel(string job, int level) {
            return F(nameof(JobLevel), "{0} level {1}", job, level);
        }

        /// <summary>XP progress for the header, e.g. "XP 72 of 160".</summary>
        public static string Xp(int cur, int next) {
            return F(nameof(Xp), "XP {0} of {1}", cur, next);
        }

        /// <summary>An element's resistance value, e.g. "defense 8%".</summary>
        public static string ElementDefense(string value) {
            return F(nameof(ElementDefense), "defense {0}", value);
        }

        /// <summary>An element's bonus-damage value, e.g. "damage 0%".</summary>
        public static string ElementDamage(string value) {
            return F(nameof(ElementDamage), "damage {0}", value);
        }

        // --- Monster corral --------------------------------------------------------------------

        public static string CorralHeader => T("Monster Corral");

        /// <summary>The unit after a monster's health fraction, e.g. "12 of 20 HP".</summary>
        public static string HpUnit => T("HP");

        /// <summary>Spoken by the ally (Y) family when the hero has no summons or pet out.</summary>
        public static string NoAllies => T("no allies");

        /// <summary>An ally's remaining lifespan for a temporary summon, e.g. "5 turns left".</summary>
        public static string TurnsLeft(int turns) {
            return turns == 1 ? F(nameof(TurnsLeft) + "_one", "{0} turn left", turns) : F(nameof(TurnsLeft), "{0} turns left", turns);
        }

        /// <summary>The corral count, e.g. "3 of 12".</summary>
        public static string CorralCount(int count) {
            return F(nameof(CorralCount), "{0} of 12", count);
        }

        // Per-monster spoken bits.
        public static string Happiness => T("happiness");
        public static string Weight => T("weight");
        public static string Rarity => T("rarity");
        public static string Beauty => T("beauty");

        /// <summary>The food meter as "fed N of M".</summary>
        public static string FoodMeter(int cur, int max) {
            return F(nameof(FoodMeter), "fed {0} of {1}", cur, max);
        }

        /// <summary>Spoken on a monster whose happiness is below the pet threshold.</summary>
        public static string TooUnhappyForPet => T("too unhappy to be a pet");

        /// <summary>Spoken on a monster still angry from an uninsured death.</summary>
        public static string AngryAtYou => T("angry at you");

        // Per-monster action verbs.
        public static string MakePetAction => T("make pet");
        public static string FeedAction => T("feed");
        public static string GroomAction => T("groom");
        public static string ReleaseAction => T("release");
        public static string ExitCorral => T("exit corral");

        /// <summary>Spoken when the player already has an active pet out and tries to take another.</summary>
        public static string AlreadyHavePet => T("you already have a pet out");

        // Food picker.
        /// <summary>The food-picker header, e.g. "feeding Sparky".</summary>
        public static string Feeding(string monsterName) {
            return F(nameof(Feeding), "feeding {0}", monsterName);
        }

        public static string NoFood => T("no food to feed");
        public static string BackToList => T("back to monster list");
        public static string Loves => T("loves this");
        public static string Hates => T("hates this");

        // --- Monster breeding ------------------------------------------------------------------

        public static string BreedHeader => T("Breed Monsters");
        public static string BreedSelectTwo => T("select two monsters");
        public static string BreedSelected => T("selected");
        public static string BreedDeselected => T("deselected");
        public static string BreedAction => T("breed selected");
        public static string BreedNeedTwo => T("select two monsters first");

        /// <summary>The breed status anchor: how many are selected.</summary>
        public static string BreedSelectionCount(int count) {
            return F(nameof(BreedSelectionCount), "{0} of 2 selected", count);
        }

        // --- Journal (Alt+Q) -------------------------------------------------------------------

        // Recipes tab.
        public static string NoRecipesKnown => T("no recipes known");
        public static string CanCook => T("can make");
        public static string NoCookingStation => T("no cooking station nearby");
        public static string MissingIngredients => T("missing ingredients");

        // Rumors / quests tab.
        public static string NoRumors => T("no active rumors");
        public static string AbandonRumor => T("abandon rumor");

        // Monsterpedia tab: a not-yet-defeated monster the player has no information on.
        public static string Undiscovered => T("undiscovered");

        // --- Cooking station (town campfire) ---------------------------------------------------

        // Row anchors.
        public static string CookPanRow => T("frying pan");
        public static string CookIngredientsRow => T("ingredients");
        public static string CookSeasoningsRow => T("seasonings");

        // Pan slots and the result readout.
        public static string CookIngredientSlot(int n) {
            return F(nameof(CookIngredientSlot), "ingredient slot {0}", n);
        }

        public static string CookSeasoningSlot => T("seasoning slot");
        public static string CookResult => T("result");
        public static string CookNoDish => T("no dish yet");

        // Empty pools.
        public static string NoCookIngredients => T("no cooking ingredients");
        public static string NoSeasonings => T("no seasonings");

        // Action button fallback labels (the game's own button text is preferred when present).
        public static string CookAction => T("cook");
        public static string ClearPanAction => T("clear pan");
        public static string RepeatMealAction => T("repeat last meal");
        public static string ExitCookingAction => T("exit");

        // Action results.
        public static string AddedToPan => T("added to pan");
        public static string SetAsSeasoning => T("set as seasoning");
        public static string RemovedFromPan => T("removed");
        public static string PanFull => T("pan is full");
        public static string NeedTwoIngredients => T("need at least two ingredients");
        public static string Cooked => T("cooked");
        public static string PanCleared => T("pan cleared");
        public static string RepeatedMeal => T("repeated last meal");
        public static string CantRepeatMeal => T("can't repeat that meal");

        // --- Item Dreams (the Dreamcaster / "Item World" window) -------------------------------

        // Stage headers.
        public static string DreamSelectItem => T("select an item to dream");

        public static string DreamSelectOrb(string item) {
            return F(nameof(DreamSelectOrb), "select an orb for {0}", item);
        }

        // Empty pools.
        public static string NoDreamItems => T("no eligible items");
        public static string NoDreamOrbs => T("no item world orbs");

        // Header counts and money.
        public static string DreamOrbCount(int count) {
            return count == 1 ? F(nameof(DreamOrbCount) + "_one", "{0} item world orb", count) : F(nameof(DreamOrbCount), "{0} item world orbs", count);
        }

        // The tribute slider: how much gold / JP the player is staking and the resulting magic
        // (extra-enchant) chance it buys.
        public static string DreamTribute(int amount, bool jp, int chancePercent) {
            return F(nameof(DreamTribute), "tribute {0}, {1} percent magic chance", jp ? Jp(amount) : Gold(amount), chancePercent);
        }

        // Action button fallback labels (the game's own button caption is preferred when present).
        public static string EnterDreamAction => T("enter dream");
        public static string ModifyItemAction => T("modify item");
        public static string ExitDreamAction => T("exit");

        // The icon-only labels on the Item Dream results screen, spoken before each number.
        public static string XpIcon => T("XP");
        public static string JpIcon => T("JP");
        public static string GoldIcon => T("gold");

        // --- Status reads (Y, Ctrl+Y) -------------------------------------------------------------

        // The three resource bars, abbreviated as the HUD shows them.
        public static string HpBar => T("hp");
        public static string StaminaBar => T("sta");
        public static string EnergyBar => T("eng");

        /// <summary>The unit after an ally's health fraction, e.g. "12 of 20 health".</summary>
        public static string HealthUnit => T("health");

        /// <summary>Charge toward an extra turn, e.g. "40 percent ct".</summary>
        public static string ChargeTime(int percent) {
            return F(nameof(ChargeTime), "{0} percent ct", percent);
        }

        public static string Level(int level) {
            return F(nameof(Level), "Level {0}", level);
        }

        /// <summary>Prefix for a harmful status effect.</summary>
        public static string BadStatus => T("bad:");

        /// <summary>A status effect's remaining duration, e.g. "3 turns".</summary>
        public static string Turns(int turns) {
            return turns == 1 ? F(nameof(Turns) + "_one", "{0} turn", turns) : F(nameof(Turns), "{0} turns", turns);
        }

        /// <summary>A creature's health as a percentage, e.g. "40% hp".</summary>
        public static string HpPercent(int percent) {
            return F(nameof(HpPercent), "{0}% hp", percent);
        }

        public static string HealthCritical => T("Warning, health critical");
        public static string HealthLow => T("Health low");

        // --- Map reads (S, H, the exploration cursor, the scanner) --------------------------------

        public static string NoMonstersInSight => T("no monsters in sight");
        public static string NoPointsOfInterest => T("no points of interest in sight");
        public static string NoTerrainInSight => T("no terrain in sight");

        /// <summary>An item lying on a tile, e.g. "item: Healing Flask".</summary>
        public static string ItemOnTile(string name) {
            return F(nameof(ItemOnTile), "item: {0}", name);
        }

        public static string OffMap => T("off map");

        // Terrain words.
        public static string Lava => T("lava");
        public static string Water => T("water");
        public static string Mud => T("mud");
        public static string Electrified => T("electrified");
        public static string Laser => T("laser");
        public static string Tree => T("tree");
        public static string Grass => T("grass");
        public static string Ground => T("ground");
        public static string Wall => T("wall");
        public static string MapEdge => T("map edge");
        public static string Nothing => T("nothing");
        public static string Hole => T("hole");

        // Stairs named without the game's own line.
        public static string Portal => T("portal");
        public static string StairsUp => T("stairs up");
        public static string StairsDown => T("stairs down");

        /// <summary>The Waterway entrance in town, whose trigger has no name of its own.</summary>
        public static string WaterwayEntrance => T("Riverstone Waterway entrance");

        // The exploration cursor.
        public static string Edge => T("edge");
        public static string Skipped => T("skipped");

        public static string Tiles(int count) {
            return count == 1 ? F(nameof(Tiles) + "_one", "{0} tile", count) : F(nameof(Tiles), "{0} tiles", count);
        }

        public static string Unexplored => T("unexplored");
        public static string CursorFollowOn => T("cursor follow on");
        public static string CursorFollowOff => T("cursor follow off");
        public static string Centered => T("centered");

        /// <summary>Alt+Shift+K on a tile with no creature the hero could turn on or command.</summary>
        public static string NothingToChallenge => T("no friendly or neutral creature there");

        // The combat log (Ctrl+brackets).
        public static string NoLogHistory => T("no log history");
        public static string Oldest => T("oldest");
        public static string Latest => T("latest");

        // The scanner.
        public static string Gone => T("gone");
        public static string NothingInRange => T("nothing in range");
        public static string NothingSelected => T("nothing selected");
        public static string AutoJumpOn => T("auto jump on");
        public static string AutoJumpOff => T("auto jump off");
        public static string Rescanned => T("rescanned");

        /// <summary>A terrain patch's size, e.g. "4 by 3".</summary>
        public static string Size(int width, int height) {
            return F(nameof(Size), "{0} by {1}", width, height);
        }

        /// <summary>How much of a terrain patch's bounding box it fills, e.g. "60% filled".</summary>
        public static string Filled(int percent) {
            return F(nameof(Filled), "{0}% filled", percent);
        }

        // Scanner categories.
        public static string ScanAll => T("All");
        public static string ScanVisible => T("Visible");
        public static string ScanMonsters => T("Monsters");
        public static string ScanItems => T("Items");
        public static string ScanServices => T("Services");
        public static string ScanStairs => T("Stairs");
        public static string ScanObjects => T("Objects");
        public static string ScanTerrain => T("Terrain");
        public static string ScanOther => T("Other");

        // Navigation aids (F-keys).
        public static string WallEcho => T("wall echo");
        public static string ObjectRadar => T("object radar");

        // --- Targeting ------------------------------------------------------------------------------

        public static string ValidTarget => T("valid target");
        public static string InvalidTarget => T("invalid target");
        public static string NoValidTiles => T("no valid tiles");
        public static string NoTargetsInArea => T("no targets in area");
        public static string NoTargetsInRange => T("no targets in range");

        /// <summary>A cursor-placed shape's blast size, e.g. "radius 2".</summary>
        public static string Radius(int n) {
            return F(nameof(Radius), "radius {0}", n);
        }

        /// <summary>A directional shape's length, e.g. "range 4".</summary>
        public static string Range(int n) {
            return F(nameof(Range), "range {0}", n);
        }

        public static string TargetCount(int count) {
            return count == 1 ? F(nameof(TargetCount) + "_one", "{0} target", count) : F(nameof(TargetCount), "{0} targets", count);
        }

        /// <summary>The targets left unspoken past the cap, e.g. "and 3 more".</summary>
        public static string AndMore(int count) {
            return F(nameof(AndMore), "and {0} more", count);
        }

        // Shape names, used when the game has no name of its own for the shape.
        public static string ShapeCone => T("cone");
        public static string ShapeClaw => T("claw");
        public static string ShapeArc => T("arc");
        public static string ShapeLine => T("line");
        public static string ShapeSquare => T("square");
        public static string ShapeCircle => T("circle");
        public static string ShapeBurst => T("burst");
        public static string ShapeCross => T("cross");
        public static string ShapePoint => T("point");

        // --- Autowalk -------------------------------------------------------------------------

        public static string WalkingTo => T("walking to");
        public static string AlreadyThere => T("already there");
        public static string NoRoute => T("no known route");
        public static string StraightLine => T("straight line");
        public static string Arrived => T("arrived");
        public static string WalkCancelled => T("walk cancelled");
        public static string WalkInterrupted => T("walk interrupted");
        public static string WalkTookDamage => T("stopped, taking damage");
        public static string WalkHostileSeen => T("stopped, enemy in sight");
        public static string WalkBlocked => T("stopped, blocked by");
        public static string WalkStuck => T("stopped, can't get closer");
        public static string TargetIs => T("target");
        public static string Exploring => T("exploring");
        public static string ExploreDone => T("nothing left to explore that you can reach");
        public static string ExploreFound => T("found");
        public static string Cursor => T("cursor");

        /// <summary>Marks a pet or summon in the H monster read, so it is not mistaken for a threat.</summary>
        public static string Ally => T("ally");

        /// <summary>A stairway whose destination the game hides (it shows "??????").</summary>
        public static string UnknownDestination => T("unknown destination");

        // --- Job change (the healer's job grid, in game) ---------------------------------------

        /// <summary>Marks the hero's current job in the in-game job-change grid; choosing it does nothing.</summary>
        public static string CurrentJob => T("current job");

        // --- Crafting box (Dawn of Dragons frog crafter) ---------------------------------------

        public static string PutInBox => T("put in the box");
        public static string TakenFromBox => T("taken back");
        public static string BoxEmpty => T("the box is empty");
        public static string NoRecipeMatches => T("no recipe matches");

        // --- Casino games ------------------------------------------------------------------------

        /// <summary>The three slot reels after a spin, e.g. "reels 2, 2, 5" (symbols numbered 1-5
        /// from least to most valuable, as the game ranks them).</summary>
        public static string SlotReels(int a, int b, int c) {
            return F(nameof(SlotReels), "reels {0}, {1}, {2}", a, b, c);
        }

        // --- Campaign select (Legend of Shara, new game) ---------------------------------------

        /// <summary>How the campaign screen is driven, said after its title until a campaign is highlighted.</summary>
        public static string CampaignHint => T("left or up for Mirai, right or down for Shara, then enter");

        // --- Credits -----------------------------------------------------------------------------

        public static string CreditsHint => T("Credits. Escape returns to the title screen.");

        // --- Launch screen (the Display Settings dialog shown before the title) ----------------

        /// <summary>Spoken once when the launch dialog appears, after its title.</summary>
        public static string LaunchHint =>
            T("Enter to play. Up and down arrows move through resolution, window mode, display, and the show-at-launch checkbox; space or enter changes them.");

        public static string Checked => T("checked");
        public static string NotChecked => T("not checked");
        public static string Checkbox => T("checkbox");
        public static string Button => T("button");
        public static string Dropdown => T("dropdown");
        public static string Unavailable => T("unavailable");

        // --- Title-screen language row (the game's own picker is a mouse-only flag dropdown) ---

        /// <summary>The row's first node: "Language: English", then how to use the row.</summary>
        public static string LanguageHeader(string current) {
            return F(nameof(LanguageHeader), "Language: {0}", current);
        }

        public static string LanguageHint => T("right arrow for the other languages, enter on one to switch");

        // --- Installed mods (the title screen's player-mod list) ------------------------------------

        public static string InstalledMods => T("installed mods");
        public static string NoModsInstalled => T("none installed");

        public static string ModCount(int count) {
            return count == 1 ? F(nameof(ModCount) + "_one", "{0} mod", count) : F(nameof(ModCount), "{0} mods", count);
        }

        public static string CloseAction => T("close");

        /// <summary>A game language's own name, keyed by its <c>EGameLanguage</c> member name. The
        /// non-Latin names carry the English one too, since the voice reading them may not know the
        /// script. The game's flag buttons are images, so it has no text of its own to reuse.</summary>
        public static string LanguageName(string gameLanguage) {
            switch (gameLanguage) {
                case "en_us":
                    return "English";
                case "de_germany":
                    return "Deutsch";
                case "jp_japan":
                    return "日本語, Japanese";
                case "es_spain":
                    return "Español";
                case "zh_cn":
                    return "简体中文, Chinese";
                default:
                    return gameLanguage;
            }
        }
    }
}
