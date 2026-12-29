# Home Decor settings

Settings live in `BepInEx\config\com.dev.survivallog.homedecor.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` shows as item cards you pick from every item in the game, and the screen says when a piece cannot use a list.

## Home

| Setting | Default | What it does |
| --- | --- | --- |
| `BuiltInCabinets` | `true` | On, the cabinets that hang on your home's walls from the start are real furniture. You can move them, take them down, dye them and store things in them. Off, they are part of the wall again. A cabinet you moved or that holds things stays where it is, and an empty one at its own spot goes back to being part of the wall. Nothing you stored is ever deleted. |

## WideWallCabinet

The Wide Wall Cabinet. Its storage size also counts for the wide cabinet on the ground floor of your first home.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `8` | How many slots wide its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `8`. |
| `StorageHeight` | `6` | How many slots high its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `10`. |
| `Materials` | `20106:4, 20376:2, 20362:2` | What it takes to craft the piece, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20376 Wood Strip and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `35` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## SmallWallCabinet

The Small Wall Cabinet. Its storage size also counts for the three cabinets upstairs in your first home and the one at the neighbor girl's.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `6` | How many slots wide its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `8`. |
| `StorageHeight` | `4` | How many slots high its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `10`. |
| `Materials` | `20106:2, 20376:2, 20362:1` | What it takes to craft the piece, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20376 Wood Strip and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `20` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove Home Decor, then load your save. Every package from this mod becomes a Wardrobe package, wherever it is in the save. Empty cabinets that still hang where they started are taken down, and the old cabinets show on the wall again. Cabinets you placed, moved or filled are already saved as Wardrobes, so nothing in them is lost. The shops stop selling the pieces. Then save, quit and remove `HomeDecor.dll`. `BepInEx\LogOutput.log` lists what was changed. Turning this off again does not change anything back. |
