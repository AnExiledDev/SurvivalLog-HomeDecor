# Home Decor

The cabinets that hang on the walls of your home in Survival Log become real furniture. Move them, take them down, dye them and keep things in them. You can craft more at the workbench, or buy them in the furniture shops before the disaster.

## The cabinets in your home

After the disaster, five cabinets hang on the walls of the homes. They used to be part of the wall. With this mod they are furniture:

- Your first home: one wide cabinet on the ground floor, and three cabinets upstairs.
- The neighbor girl's home: one small cabinet on the ground floor.

Each one has storage, and you can move it to another wall spot, pack it up, take it down or dye it. The ground floor cabinet holds as much as a Wide Wall Cabinet. The other four hold as much as a Small Wall Cabinet.

The `BuiltInCabinets` setting turns this off. A cabinet you moved or that holds things then stays where it is. An empty one at its own spot goes back to being part of the wall. Nothing you stored is ever deleted.

## Crafted cabinets

| Piece | Storage | Production level | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- | --- |
| Wide Wall Cabinet | 8 x 6 | 2 | 4 Wooden Plank, 2 Wood Strip, 2 Iron Parts | 35 | 2 |
| Small Wall Cabinet | 6 x 4 | 2 | 2 Wooden Plank, 2 Wood Strip, 1 Iron Parts | 20 | 2 |

Both go on a wall spot. You can craft one in any of the game's 8 colors, or dye it later like other furniture. These are the defaults, and you can change all of them. Taking a piece down gives back about half of its materials.

A cabinet never gets smaller than what it holds. If you make the storage smaller and things in it need more room, it keeps that room until you take them out.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets three buttons. **Show pieces** lists the numbers each piece is using. **Show built-in cabinets** says for each cabinet in your home whether it stands, is packed or was taken down, and whether the old one on the wall is hidden. **Unlock all recipes now** unlocks both recipes right away.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.homedecor.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves each cabinet as a Wardrobe, and the mod turns it back when the save loads. Without the mod, the save still loads and your cabinets become Wardrobes, with everything still inside. A Wardrobe stands on the floor, so one left on a wall spot looks out of place. Pack it up and place it somewhere else.

## Uninstall

A package from this mod in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every package from this mod, wherever it is, becomes a Wardrobe package, and the shops stop selling the pieces. Empty cabinets that still hang where they started are taken down. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `HomeDecor.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.homedecor.cfg` from `BepInEx\config`.

Without the mod, the old cabinets show on the walls again, even where you took one down. A cabinet you moved or filled stays as a Wardrobe, so you may see the old cabinet and that Wardrobe both.

The mod comes in English, Chinese, Korean, Japanese, Russian and French. Korean, Japanese, Russian and French are machine translations. The furniture's names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.25706.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.50.0 or newer. Home Decor does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. Each piece's materials show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `HomeDecor-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-HomeDecor/releases/latest) and extract it into the game folder too. It puts `HomeDecor.dll` in `BepInEx/plugins`.

## Configuration

See [CONFIG.md](CONFIG.md).

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## License

MIT
