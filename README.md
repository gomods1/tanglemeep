# Tangledeeper

A screen-reader accessibility mod for **Tangledeep** (Impact Gameworks), aiming
to make the turn-based roguelike fully playable by the blind.

## IMPORTANT: Read this First

Tangledeeper started as Austin Hicks' Tanglebeep (https://github.com/ahicks92/tanglebeep), which is no longer developed there. It continues at https://github.com/gomods1/tanglemeep.

It is not as polished as, e.g., Factorio Access, and is opinionated. Keybinding, gamepads, and the mouse are not supported.

This game also doesn't make a good first game even for the sighted. While not as complicated spatially as something like Factorio, the game itself assumes you know how roguelikes work and does not hold your hand in any way.

And finally this isn't complete.  The game is playable but not everything works and you probably can't yet win.

## Installing

Download TangledeepAccessibilityInstaller.exe from the latest release (https://github.com/gomods1/tanglemeep/releases/latest) and run it. It finds Tangledeep through Steam (for a GOG or other copy, browse to the game folder), installs the BepInEx 5 mod loader and the mod, and can update or uninstall it later. Run it again whenever a new version is out. It works with the screen reader; run it with --cli for a plain console version.

Tangledeeper cannot share the game with another accessibility mod such as TangledeepAccess (they fight over speech and keys, and TangledeepAccess uses a different BepInEx version). The installer refuses until the other mod is out of the game folder, and tells you what to move.

If something doesn't work, open an issue at https://github.com/gomods1/tanglemeep/issues.

### Building from source

You need the .NET CLI and Tangledeep through Steam or GOG.  Run setup-bepinex.ps1 once (it installs the BepInEx mod loader into the game, and checks for another accessibility mod the same way the installer does), then build.ps1 to build and install the mod. Run build.ps1 again whenever you update the mod; run setup-bepinex.ps1 again if a game update removes BepInEx. The scripts find the game as long as it was installed through Steam or GOG.

## Getting Started

When the game starts, a Display Settings window comes up before the title screen. The mod reads it out: press Enter to play. To stop it appearing on every launch, arrow down to the "show dialog at next launch" checkbox and press space to untick it.

### Changing the language

The game's language picker is a flag menu that only works with the mouse, so the mod adds a
language row at the bottom of the title screen's main menu, below Quit. It reads the current
language; press right arrow to move through the others (English, 日本語 / Japanese, Deutsch,
Español, 简体中文 / Chinese) and Enter on one to switch. The game then says to restart: quit and
start the game again, and it comes up in the new language. The first time you start the game it
asks about your keyboard layout first; answer that and the main menu with the language row
follows.

The mod speaks in the language you pick too. Everything it adds (directions, hints, menu labels,
the scanner, autowalk) is translated into all five of the game's languages, and it switches as
soon as you choose, even before the restart. Game terms follow the game's own translation (for
example PO and PV in Spanish, where English says JP and HP). Where the game itself has no
translation for a piece of text, the game falls back to English, and so does what the mod reads
from it.

### Installed mods

Below the language row, "installed mods" opens the game's list of player mods (sprite and balance
packs). Each mod is a row: Enter turns it on or off, `k` reads its description. "close" at the
bottom shuts the list and saves your choice. Browsing and uploading on the Steam Workshop happen in
Steam's own windows; the mod reads those as a plain list of their text and buttons, which has not
been tested much.

Whenever you arrive on a map (loading a save, taking stairs, a portal) its name is announced, e.g. "Cedar Caverns (1F)".

Tangledeep is a turn-based roguelike. This means that nothing happens unless time advances, and you have as much time as you want to explore. The mod remaps a bunch of controls, as explained in this readme, and then offers some features.  The basic flow is like this:

- You move with q, w, e, a, d, z, x, c which form a square.  S in the center reads the position of your character
- You move an exploration cursor with u, i, o, j, l, m, comma, dot.  K in the center announces the position of this cursor.
- You get to game UIs with alt+number keys.
- A factorio-like scanner exists on home, end, page up, page down

There are a number of navigational aids which add audio cues.  You can learn these by playing the game. The one that is on by default is wall tones. The noise you hear every time you move indicates how far walls are in the 4 cardinal directions.  Navigational aids are toggled with ctrl + the f keys, and can be run exactly once with shift + f keys.  In this case, wall tones are controlled with f1.  There is also an object radar on f2, which sweeps everything in view and pings each thing by direction.

Some announcements are read from your combat log, a feature provided by the game.  You can navigate the combat log with ctrl + brackets.  Some story information goes here as well.

Many things have tooltips.  You read these with `k`.

UIs are like Factorio Access for those who are familiar. For those who aren't, actions and the like often show up on rows adjacent to the item in a menu. That is, moving left and right is as possible as moving up and down.

To type text (your character's name, a pet's name), press Enter on the text box; see Typing Text below.


## Controls

### Gameplay and Combat

- Move, target: q w e a d z x c, or arrow keys
- Use flask: semicolon
- Read what the flask restores (amount and turns): shift + semicolon
- Use town escape: p
- Toggle between equipped weapons: brackets, or f5-f8 to swap to a slot directly (the new weapon and its slot number are announced)
- Use stairs, confirm: enter
- Use monster mallet: t
- Fire ranged weapon: f
- Use shovel: v
- Pick up item: g
- Announce your status (hp, effects, etc): y. With Dawn of Dragons' dragon soul equipped it
  includes your Dragon Limit percentage; a Gambler hears the cards in hand and what the poker
  hand does. A Gambler's new cards are also announced as they are drawn.
- Cycle through your pets/summons: ctrl + y (next), ctrl + shift + y (previous) — announces the ally's name, direction, and status
- Repeat the current pet/summon's status: shift + y
- Command the current pet/summon (follow distance, abilities, come here, attack, dismiss): alt + y
- Read your current tile (map, coordinates, terrain, items, exits): s
- Repeat the last thing spoken: apostrophe
- Step through the combat log: ctrl + left bracket / ctrl + right bracket
- Announce hostiles near you: h (wounded monsters include their health, and your own pets and summons are marked "ally")
- Announce points of interest near you (powerups, items, gold, treasure sparkles, journal pages, containers, fountains, altars, and stairs): ctrl + h
- Announce terrain near you: alt + h
- Move the exploration cursor: u i o j l m comma dot
- Announce what the exploration cursor is on: k
- Examine what the exploration cursor is on: shift + k
- Challenge the creature on the exploration cursor: alt + shift + k. On a charmed or neutral
  monster the game asks whether to attack it; on your own pet or summon it opens its commands.
  (In the game this is the mouse's middle button, or examine mode, whose key the mod uses.)
- Skip the exploration cursor to a change: shift+cursor keys
- Toggle whether the exploration cursor returns to your character each turn: alt+k
- Recenter the exploration cursor on your character: ctrl+k
- Walk to the exploration cursor: ctrl+shift+k (see Autowalk below)
- Auto-explore: n (see Autowalk below)
- Open the game's help system: f1

### Autowalk and auto-explore

Your character can walk somewhere by itself, one normal step per turn, so everything that
happens on the way (monsters acting, items, traps) happens exactly as if you had pressed the
movement keys yourself.

- Walk to what the scanner has selected: ctrl + home
- Walk to the exploration cursor: ctrl + shift + k
- Auto-explore: n — walks to the nearest edge of the map you have not seen yet, and keeps
  going from edge to edge

The walk is announced ("walking to Stairs to Cedar Caverns (1F), 15 right, 1 up") and so is
how it ended. It stops by itself:

- when it arrives ("arrived"). If something stands on the target (a merchant, a monster), you
  stop next to it instead: a walk never starts a conversation or an attack.
- when a monster you could not see before comes into view ("stopped, enemy in sight", with its
  name and position), or when you take damage
- when a menu, a conversation or a story scene starts ("walk interrupted")
- when the only way is past a creature or a breakable object such as a pot ("stopped,
  blocked by Moss Jelly, 1 up") — routes go around these whenever there is another way
- when there is no known route ("no known route", with the straight-line direction), or the
  character cannot get any closer
- auto-explore also stops when it finds something new — an item, treasure, stairs or a
  character ("found Sparkling Treasure, 3 left") — and says "nothing left to explore that you
  can reach" when the floor is done. Press n again to keep exploring.

When a walk stops for an enemy, a find or something in the way, that thing becomes the scanner's selection, so
ctrl + home walks straight to it and shift + home examines it.

Press any key to stop a walk yourself. Routes only use ground you have already seen (in town,
where the whole map is shown, that is everywhere), go around solid objects and creatures, and
strongly avoid lava, electrified floors and lasers.

### Targeting

You enter targeting when you fire a ranged weapon (f) or use a targeted ability or item from a
hotbar slot. While targeting, the movement/target keys (q w e a d z x c, or the arrow keys)
drive the aim, enter confirms, and escape cancels. What those keys do — and what the mod
speaks — depends on the ability's shape:

- **Point and placed-area abilities** move a cursor over the map. The mod reads the tile under
  the cursor: what's on it, its direction and distance from you, and whether it's a valid
  target. While aiming these, the brackets jump the cursor straight to a valid target: `]` to
  the next monster you can hit, `[` to the previous (skipping empty tiles). Each landing target
  is announced; "no targets in range" if there is nothing to hit.
- **Line, cone, claw, and arc abilities** rotate the shape around you instead of moving a
  cursor. The mod reads the shape, the direction it now points, its range, and every enemy
  caught in the affected area. Cones snap to the four cardinal directions; lines aim in all
  eight. Shapes the game lets you spin (r, the mouse wheel or the gamepad rotate control) —
  including Spell Shaper's reshaped spells — re-announce as you spin them. For a shape you place
  with the cursor that can also turn, r is the only key that turns it.

**Where each shape sits.** Aiming without sight means knowing the anchor point of the effect:

- **Ray / beam** (a line that fires from you): you are at the near end, and the line extends
  outward in the aimed direction only.
- **Line** (a segment placed on the cursor): the cursor is the middle of the line, which
  reaches equally far in both directions along its axis.
- **Square** (an area on the cursor): the cursor is the center tile, not a corner — a range-1
  square is the 3-by-3 block around the cursor.
- **Cone**: you are the apex, but your own tile is not included; the wedge starts one tile out
  and widens by one tile per step.

### Navigation aids

Audio cues you turn on and off. Ctrl + an f-key toggles an aid; shift + the same f-key runs it exactly once.

- Wall echo (on by default): f1 — tones for how far the walls are in the 4 cardinal directions, played as you move
- Object radar: f2 — sweeps everything in view and pings each thing by direction

### The Hotbar

The game has two hotbars ("bars"). The mod drops the game's swap mechanic and makes both
bars directly reachable instead — bar 1 on the bare keys, bar 2 with Ctrl held:

- Use a bar 1 slot: 1-8
- Use a bar 2 slot: Ctrl+1-8
- Read bar 1: backtick
- Read bar 2: Ctrl+backtick
- Assign the selected thing to bar 1: 1-8 in the appropriate menu (skills for abilities,
  consumables for items)
- Assign the selected thing to bar 2: Ctrl+1-8 in that menu

You can't clear hotbars, but you can reassign any slot whenever you want.

### Scanner

The mod offers a factorio-like scanner:

- Move the exploration cursor to the scanner: home
- Walk to what the scanner has selected: ctrl+home
- Toggle whether the exploration cursor jumps to things as you scan them: alt+home
- Examine what the scanner is on: shift + home
- Refresh the scan: end
- Move between items in a category: page up/down
- Move between categories: ctrl + page up/down

## UI

Open with alt + one of the following:

- Inventory: 1
- Equipment: 2
- Skills: 3
- Character screen: 4
- Journal (recipes, rumors, monsterpedia): q
- Open the options menu/save/quit: escape from the main game screen

Navigating and reading:

- Move around: arrow keys or movement keys
- Move as far in a direction as possible: shift +  movement keys
- Read tooltip: k
- Compare item to equipped: ctrl + k
- Favorite or trash an item: f or minus
- Search: the inventory, equipment, shop and Item Dreams screens have a "search" row. Press
  Enter on it and type (see Typing Text); the list then holds only the matches. Words are matched
  against item names, descriptions, item types and magic properties. Separate several terms with
  commas, put "or" between alternatives, and narrow with "new", "favorite", "trash", "rarity:"
  (e.g. "rarity:legendary", in the game's language), or "rankabove:" / "rankbelow:" and a number.
  Search again with an empty box to see everything.
- Confirm past a warning (e.g. selling a favorited item): ctrl + enter
- Adjust inline sliders: left/right arrow, add shift for bigger increments
- Close a UI: escape. The game does not always play a sound for this, that's not a mod bug.

### Journal (recipes, rumors, monsterpedia)

The journal (alt + q) has a tab bar as its first row — left/right moves across the tabs
(recipes, rumors, monsterpedia) and confirm switches to the focused tab; the selected tab
is read as "selected". From any tab move down into that tab's content. (The game's combat
log tab is not included here — read it in-game with ctrl + the bracket keys instead.)

- Recipes: each known recipe is a row, marked "can make" when you have the ingredients.
  `k` reads its full description (ingredients, healing, effects); confirm cooks it, but
  only next to a cooking station and with the ingredients on hand (otherwise it says why).
- Rumors: your active quests. Each is a row; the objective text is read on focus, `k`
  reads the rewards. Move right to "abandon rumor" and confirm to give a quest up (this
  opens the usual confirmation).
- Monsterpedia: every monster in the compendium, one per row — its name once you've
  defeated one, else "undiscovered". `k` reads the game's progressive entry: more detail
  (stats, weapon, abilities, attributes) unlocks as your kill count for that kind grows.
  This is a long flat list for now; a search is planned.

### Cooking station

The town cooking station (talk to the chef and choose to cook) is a little workbench,
laid out as rows:

- Frying pan: three ingredient slots, a seasoning slot, and the last dish cooked.
  Confirm on a filled slot takes that item back out of the pan.
- Ingredients / seasonings: two rows listing what you can cook with (name and how many
  you have); confirm adds one to the pan, `k` reads its tooltip.
- Actions: cook, clear pan, repeat last meal, exit.

Fill the pan with at least two ingredients (plus an optional seasoning) and cook — the
dish you made is read out. As in the normal game there is no preview; you cook to find
out what a combination makes.

### Item Dreams

The Item Dreams window (talk to the Dreamcaster and choose to dream an item) enchants a
piece of gear by spending an Item World Orb and diving into a generated "dream". It is a
two-stage menu:

- First, a list of your eligible gear. The header reads how many item world orbs you have
  and your gold and JP; `k` on an item reads what dreaming it would do. Confirm picks it.
- Then, a list of your orbs. Each orb reads its name and, against the item you chose,
  whether it can be applied (or why not — already has that mod, wrong slot, no free slots,
  conflicts); `k` reads the orb's full tooltip. Confirm picks it.

Once an orb is picked, an actions row appears: a **tribute** slider (left/right to stake
more gold or JP, shift to jump to none/max — staking more raises the percent chance of an
extra enchant, which is read out), **enter dream**, **modify item** (remove mods, when the
item allows it), and **exit**. Entering or modifying hands off to the usual dialog.

Escape backs out one stage at a time (orb back to the orb list, the orb list back to the
item list, the item list closes the window), the same as the sighted controls.

### Monster Corral, Pets, and Breeding

The monster corral (talk to the ranch keeper, then "View Monsters") is navigated like
any other UI. Each monster is a row; left/right moves through its actions:

- Make pet: take the monster out as your active pet (it must be happy enough)
- Feed: opens a food list — pick a food to feed it; its reaction is read out
- Groom: opens the grooming menu (a normal dialog)
- Release: asks for confirmation, then lets the monster go for good
- `k` on a monster reads its full info: powers, weapon power, core stats, beauty
  effect, known food likes/dislikes, and how it feels about every other monster

Breeding (share a romantic meal with the keeper) lists your monsters; confirm on a
monster to select it, pick two, then "breed selected". With two chosen, the header
reads each one's feelings toward the other and whether they're willing.

Naming a newly tamed or bred monster uses a text box: press Enter on "text box" to type a
name (see Typing Text below). The naming prompt's "Random" and "That's the name!" buttons
work too (the latter lets the keeper name it for you).

### Changing Jobs

Ask the healer to change your job (or read a job change scroll) and the job list opens,
the same list as in character creation. The first line reads the price. Each job reads
its full description and any unspent JP you have banked in it; your current job is marked
"current job" and can't be picked. Confirm a job to switch to it; escape backs out without
paying.

### Casino

At the slots, blackjack and cee-lo tables, the first line reads the table's text: your bet,
your gold, the hands or dice, and the last result. Below it are whatever buttons the table
shows right now (deal / roll / play, hit and stay, exit). Confirm one and the new hands, dice
or reels and the result are read out. The slot reels are numbered 1 to 5, from least to most
valuable symbol. Escape leaves the table.

### Crafting (Dawn of Dragons)

The frog crafting box lists your items, then the items in the box, then "craft" and "exit".
Confirm an item in your bag to put one in the box; confirm one in the box to take it back.
`k` reads an item's tooltip. Craft makes whatever recipe the box's contents match (the
crafted items are read out), or says no recipe matches. As in the normal game there is no
preview.

### Campaign select (Legend of Shara)

With Legend of Shara installed, a new game first asks which campaign to play. This screen
uses the game's own keys: left or up highlights Mirai's story, right or down Shara's, and
each reads its description. Enter starts the highlighted one.

### Credits

When the credits roll, up and down read the team credits and the closing message. Escape
returns to the title screen.

### Other screens

Every screen the game shows on keyboard has its own reader above. If one ever turns up
that doesn't, the mod still reads it with the game's own controls: arrow keys move the
game's cursor and the focused item is read, Enter confirms, escape backs out. Free play
keys (scanner, cursor and so on) stay off while such a screen is open. Please report any
screen where this happens, so it can get a proper reader.

The title screen's popups (the daily and weekly challenge leaderboards, Steam messages) are read
as a list: each score is a row with its rank, name and score, each button a row Enter presses.
Escape closes the leaderboard.

Not covered: the key remapping screen (the mod sets the keys itself).

## Typing Text

Wherever the game asks you to type — your character's name, a monster's name, any prompt
with a text box — press Enter on it to start typing. The current text is read and starts
selected, so typing replaces it; press right arrow first to keep it and add to its end.

- Each character you type is spoken. Whatever your keyboard types works, accented letters
  and ñ included.
- Backspace deletes the last character and says which one.
- Tab reads back everything typed so far.
- Enter accepts the text; escape cancels and leaves the box as it was.

## Game Bugs

These are bugs in vanilla Tangledeep itself, not in the mod. They are documented here
because, without sight, a silent vanilla dead-end is indistinguishable from a mod
failure — so if you hit one, you know it is the game, not us.

- **The town "Fast Travel" button silently does nothing until you have two
  waypoints.** Standing on the dungeon stairs in Riverstone Camp opens a "Travel
  Destination" dialog with a **Fast Travel** button. The button is always fully enabled
  (it is not greyed out — verified against the live game), but pressing it closes the
  dialog and opens the waypoint list *only if you have at least two reachable waypoint
  destinations*. Cedar Caverns 1F is always one; until you have explored a second
  waypoint floor, there is only one destination, so the button closes the dialog and
  opens nothing — no message, no sound. A sighted player at least sees the dialog vanish;
  for us it is pure silence. Nothing is wrong with the mod or your save — you just have
  not discovered a second waypoint yet. (Verified in the decompiled source:
  `TryFastTravelMenu` → `BeginFastTravelDialog`, which requires `Count >= 2`.)
