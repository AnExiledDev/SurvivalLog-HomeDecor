# Home Decor

The cabinets that hang on the walls of your home in Survival Log become real furniture. Move them, take them down, dye them and keep things in them. You can place more of them from a decoration screen in Planning Mode, or buy them in the furniture shops before the disaster.

It also adds over 400 things to make a home look lived in: chairs, rugs, plants, food, books, tools, fences, small things for your shelves, and lamps that light up the room.

## The cabinets in your home

After the disaster, five cabinets hang on the walls of the homes. They used to be part of the wall. With this mod they are furniture:

- Your first home: one wide cabinet on the ground floor, and three cabinets upstairs.
- The neighbor girl's home: one small cabinet on the ground floor.

Each one has storage, and you can move it to another wall spot, pack it up, take it down or dye it. The ground floor cabinet holds as much as a Wide Wall Cabinet. The other four hold as much as a Small Wall Cabinet.

The `BuiltInCabinets` setting turns this off. A cabinet you moved or that holds things then stays where it is. An empty one at its own spot goes back to being part of the wall. Nothing you stored is ever deleted.

## The decoration screen

Open Planning Mode and press **Decorate** in the bottom right corner. The screen shows a picture of every decoration, with what it costs. There is a tab for each kind of decoration, a search box, a button that shows only what you can make now, and a slider for the size of the pictures.

1. Pick a decoration. If it comes in colors or versions, pick one too. They all share one picture on the screen.
2. Press **Place**, then click a spot in your home. It appears right away and takes its materials from your bag and storage.
3. Keep clicking to place more. Right click or press Esc to stop.

To take a decoration back, click it while the screen is open. You get all of its materials back. A cabinet has to be empty first.

Everything costs only scraps you can pick up: Scrap Paper, Broken Glass, Waste Plastic, Scrap Metal and Wood Chips. Nothing has to be crafted first, and no Production level is needed. The decorations are not in the workbench list.

## Cabinets to add

| Piece | Storage | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- |
| Wide Wall Cabinet | 8 x 6 | 12 Wood Chips, 4 Scrap Metal | 35 | 2 |
| Small Wall Cabinet | 6 x 4 | 8 Wood Chips, 2 Scrap Metal | 20 | 2 |

The wide one is a kitchen cabinet with a range hood in the middle. The small one is a bathroom cabinet with open shelves. Both go on a wall spot. You can place one in any of the game's 8 colors, or dye it later like other furniture. These are the defaults, and you can change all of them.

A cabinet never gets smaller than what it holds. If you make the storage smaller and things in it need more room, it keeps that room until you take them out.

## Over 400 decorations

The screen has 420 more decorations: furniture, rugs, plants, food, books, tools, wall pieces, fences, street pieces and small things. They are only for looks. They hold nothing, and nobody eats the food or reads the books.

- **They only cost scraps.** A cup costs a few, and a big piece costs a lot more. The `CostPercent` setting changes the cost of all of them.
- **Your cat uses the ones it fits on.** It sits on the rugs, chairs, stools, benches, counters, the pillow and the folded clothes, and climbs the Christmas Cat Tree. Turn this off with the `CatUsesThem` setting. A cat tree that already stands follows that setting after you load the save again.
- **Small things can stand on furniture** with [Floor Plan](https://www.nexusmods.com/survivallog/mods/158) 0.9.0 or newer. Without it they go on the floor.
- **Some are very big**, like the power poles. They fit best outside.
- **Eight come from the Christmas DLC**, which is free on Steam. They don't show on the screen without it.

## Lamps and more

| Piece | Where it goes | Power | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- | --- |
| Wall Light | wall spot | 1 | 3 Broken Glass, 2 Scrap Metal, 1 Waste Plastic | 15 | 2 |
| Ceiling Lamp | wall spot, or the ceiling with Floor Plan | 2 | 5 Broken Glass, 4 Scrap Metal | 25 | 2 |
| Rug | medium floor spot | none | 6 Waste Plastic, 4 Scrap Paper | 30 | 2 |
| Framed Picture | wall spot | none | 4 Scrap Paper, 2 Wood Chips | 20 | 2 |
| String Lights | wall spot | none | 4 Broken Glass, 3 Waste Plastic | 15 | 2 |

These are the defaults, and you can change all of them. None of these pieces can be dyed.

- **The lamps** work like the game's wall lights. They light up while your home has power, use power while they are on, and you can turn them on and off.
- **The Ceiling Lamp** goes on a wall spot like the Wall Light. To hang it from the ceiling, you need [Floor Plan](https://www.nexusmods.com/survivallog/mods/158).
- **The Rug** takes a medium floor spot, like a Sofa. People walk right over it. It is only a decoration: nobody sleeps, naps or does yoga on it.
- **The String Lights** come from the Christmas DLC, which is free on Steam. Without the DLC they don't show on the decoration screen or in the shops. String Lights you already placed stay where they are.

With [Floor Plan](https://www.nexusmods.com/survivallog/mods/158) 0.9.0 or newer, the decoration screen lets you put each piece anywhere on the surface it is made for: the lamps and the picture on a wall, the Ceiling Lamp on the ceiling, the Rug on the floor, and the String Lights on a wall or the ceiling. Without Floor Plan, pieces go on the furniture spots of your home.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets three buttons. **Show pieces** lists the numbers each piece is using. **Show built-in cabinets** says for each cabinet in your home whether it stands, is packed or was taken down, and whether the old one on the wall is hidden. **Give scraps** puts 50 of each scrap in your bag.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.homedecor.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves each piece as furniture it already has, and the mod turns it back when the save loads:

- The cabinets save as Wardrobes.
- The Wall Light and the Ceiling Lamp save as LED Lights.
- The Rug saves as a Yoga Mat.
- The Framed Picture and the String Lights save as Collage Photo Frames.
- The other decorations save as Yoga Mats on the floor, and as Collage Photo Frames on walls and ceilings.

Without the mod, the save still loads and each piece becomes that furniture, with everything still inside. A Wardrobe stands on the floor, so one left on a wall spot looks out of place. Pack it up and place it somewhere else. A Rug becomes a real Yoga Mat, so people can do yoga on it again.

## Uninstall

A package from this mod in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every package from this mod, wherever it is, becomes a package the game has: cabinets become Wardrobe packages, lamps become Electronic Components, the Rug becomes a Yoga Mat Package, and the picture and String Lights become Collage Photo Frame Packages. The shops stop selling the pieces. Empty cabinets that still hang where they started are taken down. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `HomeDecor.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.homedecor.cfg` from `BepInEx\config`.

Without the mod, the old cabinets show on the walls again, even where you took one down. A cabinet you moved or filled stays as a Wardrobe, so you may see the old cabinet and that Wardrobe both.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The furniture's names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.26018.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.50.0 or newer. Home Decor does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Floor Plan](https://www.nexusmods.com/survivallog/mods/158) 0.9.0 or newer, to place the pieces anywhere on a wall, the floor or the ceiling instead of only on furniture spots. The Ceiling Lamp needs it to hang from the ceiling.
- Optional: the Christmas DLC, free on Steam, for the String Lights and eight other decorations.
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
