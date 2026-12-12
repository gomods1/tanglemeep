# Changelog

Each version's section becomes its release notes on GitHub (and in the installer), so the
release workflow refuses a tag without one.

## 1.1.0

First release from gomods1/tanglemeep, which continues Austin Hicks' Tanglebeep
(ahicks92/tanglebeep). Install it with TangledeepAccessibilityInstaller.exe from this release: it
finds Tangledeep through Steam, installs BepInEx 5 and the mod, and can update or uninstall it later.

- The mod speaks in the game's language: English, Spanish, German, Japanese or Chinese. It
  follows the game's setting and switches at once; game terms use the game's own translation.
- A language row on the title menu, below Quit, replaces the game's mouse-only flag picker.
- Alt+Shift+K challenges the creature on the cursor: attack a charmed or neutral monster, or
  command a pet.
- A search row on the inventory, equipment, shop and Item Dreams screens.
- Text boxes take whatever your keyboard layout types, accents included.
- Y reads Dragon Limit and the Gambler hand, Gambler draws are announced, and Shift+; reads
  what the flask restores.
- The title menu's installed mods list and its popups (leaderboards, Steam messages) are read.
- Fix: the targeting cursor no longer jumps to where the mouse sits.

## 1.0.0

- Speech works again on game build 1.61b.
- Autowalk and auto-explore; any key cancels a walk.
- Readers for the healer's job change, the casino tables, the Dawn of Dragons crafting box, the
  Legend of Shara campaign select and the end credits. Any other screen without a reader follows
  the game's own focus instead of saying "Unsupported menu".
- Type text into the game's text boxes.
- The scanner sees what is in sight, and walks follow creatures.
- Item Dream results read XP, JP and gold labels; the save-slot screen speaks its prompt.
- Refuses to install over BepInEx 6 or another plugin such as TangledeepAccess.
