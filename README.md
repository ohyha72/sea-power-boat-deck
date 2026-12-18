# Boat Deck for Sea Power

A mod for *Sea Power: Naval Combat in the Missile Age* that lets ships launch and recover boats, landing craft and small submarines from a **Boat Deck** tab next to the flight deck in the Unit Status window. You choose the boats in the mission editor.

![The Boat Deck tab](docs/boat_deck_tab.jpg)

- The game's own landing ships (Tarawa, Austin, Charleston, Newport, Fearless, Yukan) carry their landing craft, with a choice of loads.
- When you press Recover, boats steer back and meet their ship.
- Davit, crane and well-deck animations are defined in ini files only.
- Optional link to Euromod's Well Deck mod, which floods the dock when needed.
- Any ship mod can support it with a few lines of text, and code mods get an API with events and hooks.

## Folders

| Folder | What it is |
|---|---|
| [`BoatDeck`](BoatDeck) | The mod. Full documentation for players and modders is in [`BoatDeck/README.md`](BoatDeck/README.md). Worked examples are in [`BoatDeck/examples`](BoatDeck/examples), and the C# source is in [`BoatDeck/source`](BoatDeck/source). |
| [`BoatDeckMoreShips`](BoatDeckMoreShips) | Optional add-on: landing craft and animations for amphibious ships from other Workshop mods. Needs Boat Deck and those mods. |
| [`tools`](tools) | Python scripts that generated the landing-craft models, the overlays and the animations, plus a checker for `[BoatDeck]` sections. See below. |

## Installing

1. Install a code-mod loader: **Keel** (Steam Workshop) or **Anchor Chain**.
2. Download the zip from the [Releases](../../releases) page. It contains the built `BoatDeck.dll`.
3. Put the `BoatDeck` folder (and `BoatDeckMoreShips` if you want it) into `Sea Power\Sea Power_Data\StreamingAssets`.
4. Enable the mods in the game's mod manager.

## Building the DLL

You need the .NET SDK (6 or newer), the game, and Anchor Chain from the Workshop (Keel includes it).

```
cd BoatDeck/source
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Sea Power"
```

`GameDir` defaults to the standard Steam location. If Anchor Chain is not in the same Steam library's Workshop folder, add `-p:AnchorChainDir="<folder with AnchorChain.dll>"`. The game's DLLs are referenced, never copied into the repository or the build.

## tools

Run each script with Python 3 and `numpy` (`py -I script.py ...`). The usage is in the first lines of each file.

- `check_boatdeck.py`: checks every `[BoatDeck*]` section as the game sees it (keys, units, loads, parts, meshes, animations). Useful for your own ships.
- `build_overlays.py`, `build_more.py`: write the `vessels_overwrite` files.
- `build_anims.py`, `build_wells.py`: write the davit, crane and well-deck animations.
- `build_craft.py`, `usn_lcvp.py`, `rn_lcvp.py`: the landing-craft ship files and models. Some of them need intermediate data taken from your own game install, which is not included.
- `check_paths.py`: checks that animated boats don't pass through hulls. It needs the same game-derived data.

## Contributing

Issues and pull requests are welcome, especially `[BoatDeck]` sections for more ships.

## License

MIT. See [LICENSE.txt](LICENSE.txt). *Sea Power* and its assets belong to their owners. This repository contains no game files.
