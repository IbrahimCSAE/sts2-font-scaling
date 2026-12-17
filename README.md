# Font Scaler

Makes the text in Slay the Spire 2 larger: cards, tooltips, combat, events, the shop, the map and the menus.

![Knife Trap without and with Font Scaler](FontScalerMod/mod_image.png)

## Install

Download the zip from the [release](release) folder or [Nexus Mods](https://www.nexusmods.com/slaythespire2/mods/419) and unpack it into `Slay the Spire 2/mods`.

Needs Slay the Spire 2 v0.111.1 or later. Version 2 does not need BaseLib any more. If you had version 1 in the `mods` folder, delete its `FontScalerMod` folder first. Your settings are kept.

## Settings

Open **Settings > General** in the main menu or during a run. The rows are right below *Language*, and changes show at once.

| Setting | What it does |
| --- | --- |
| Text Size Mode | **Percentage** enlarges all text. **Fixed size** brings smaller text up to one size and leaves larger text alone. |
| Text Size | 100% to 300%, or 14 to 60 px |
| Card Text Size | Its own percentage for cards, or the same as other text |

At 100% the game looks exactly as it does without the mod. Settings from version 1 are kept.

## Good to know

- Text that has to fit into a box, such as a card's description, grows only as far as it fits. Long card texts therefore grow less than short ones, and a few cards are full already.
- Text above 48 px, such as the turn banner, is not enlarged by a percentage.
- The mod only changes how text is drawn, not the gameplay. As with every mod, the game keeps a separate save while mods are on. It copies your progress there the first time you play with mods, and progress made with mods does not show up when you play without them.
- The game's "Reset to Default" button does not change the text size.
- Your settings are in `mod_configs/FontScalerMod.cfg` in the game's user folder. You can delete the file after you remove the mod.

## Build

You need the .NET 9 SDK and the game. The Godot editor is not necessary.

```bash
dotnet build -c Release
dotnet test tests/FontScalerMod.Tests
```

The build finds the game through Steam and copies the mod into its `mods` folder. If it does not find the game, add `-p:Sts2Path="<game folder>"`. The tests run without the game.

## How it works

The game draws nearly all text with two classes, `MegaLabel` and `MegaRichTextLabel`. Their text comes in two kinds:

- **Fitted** text searches for the largest size that fits its box. The mod raises the upper limit of that search while it runs, so the game itself still makes sure that the text fits.
- **Fixed** text has one size from its scene. The mod sets a larger one and keeps the original on the node, so a copied label is not enlarged twice.

| Folder | Content |
| --- | --- |
| `src/Scaling` | The engine: which size each text gets (`SizeRule`), where it stands (`TextPlaces`) and how the size is applied (`FontScaler`) |
| `src/Patches` | The places where the mod hooks into the game. Each is applied on its own, so if a game update breaks one, the others keep working. |
| `src/Settings` | The player's choices and the settings file |
| `src/UI` | The rows in the settings screen |
| `tests` | Tests for the size rules and the settings file |

## Report a problem

Open an [issue](https://github.com/IbrahimCSAE/sts2-font-scaling/issues) with a screenshot, your text size and the game version. The log file `logs/godot.log` in the game's user folder helps a lot.
