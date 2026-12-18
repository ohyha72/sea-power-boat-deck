# Boat Deck - Workshop landing ships

Gives the amphibious ships of several Workshop mods their landing craft. Needs the mod **Boat Deck** (1.5.0 or newer) and the mods that contain the ships. It changes none of their files.

On Hernán Cortés, Ocean and the older Galicia the stowed LCVPs are swung out and lowered to the water by their davits, and lifted back the same way. On the Tarawa of 2000, Wasp, Juan Carlos I, Canberra, Trieste and the Galicia LPD an LCM-8 drives out of the well deck through the stern, or back in; Juan Carlos I, Canberra and Trieste open their own stern doors first, while on the others the gate is part of the ship model and the craft pass through it. On the Mistral its own EDA-R and EDA-S drive out of the dock, and the EDA-R passes through an EDA-S aboard behind it. The animations are in `animations/`; Boat Deck loads them with the key `AnimationFiles`, so the ships' own animation lists are left alone.

| Ship | Landing craft | Note |
|---|---|---|
| Tarawa class, 2000 | 7 LCM-8 | |
| Wasp class, both versions | 6 LCM-8 | |
| Juan Carlos I | 4 LCM-8 | stand-in for the similar LCM-1E |
| Canberra class, all four versions | 4 LCM-8 | stand-in for the LLC |
| Trieste, all three versions | 4 LCM-8 | stand-in for the LC23 |
| Galicia class (LPD) | 4 LCM-8 | used until the LCM-1E replaced them |
| Galicia (older dock landing ship) | 2 LCM-8 and 5 LCVP | what the model shows; none with the loadout Legion |
| Hernan Cortes | 3 LCVP | |
| Ocean, all five versions | 4 LCVP (Royal Navy) | |
| Mistral | 1 EDA-R and 2 EDA-S | the mod's own craft; there is room for two EDA-R or four EDA-S |

If the mod **Euromod Well Deck** (in "Euromod - Anchorchain Expansion Pack") is installed, the well deck of these ships is flooded automatically before a landing craft leaves or comes back, as with its **Flood Well Deck** menu entry. Pump it out from the right-click menu when you are done.

Stand-ins are used where the real craft is in neither the game nor the installed mods.

Not included: Osumi and Dokdo (their hovercraft are not available), and Garibaldi.

Select a ship and open **Boat Deck** in its Unit Status window, or **Open boat deck** in the mission editor, to choose the number of craft and their loads. The README of Boat Deck explains the rest.

Each file in `vessels_overwrite/` is for one ship or class. If you do not have the mod with that ship, you can delete its file.
