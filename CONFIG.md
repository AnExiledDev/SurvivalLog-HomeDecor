# Home Decor settings

Settings live in `BepInEx\config\com.dev.survivallog.homedecor.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` shows as item cards you pick from every item in the game, and the screen says when a piece cannot use a list.

## Home

| Setting | Default | What it does |
| --- | --- | --- |
| `BuiltInCabinets` | `true` | On, the cabinets that hang on your home's walls from the start are real furniture. You can move them, take them down, dye them and store things in them. Off, they are part of the wall again. A cabinet you moved or that holds things stays where it is, and an empty one at its own spot goes back to being part of the wall. Nothing you stored is ever deleted. |
| `MaterialsReturned` | `100` | How much of its materials a piece from this mod gives back when you take it back on the decoration screen or take it apart, in percent. `100` gives everything back. `0` gives nothing back. Any value from `0` to `100`. |

## Decorations

These two are for the 420 decorations that have no section of their own.

| Setting | Default | What it does |
| --- | --- | --- |
| `CostPercent` | `100` | How many scraps the decorations cost, in percent. `100` is their normal cost. `50` is half, `200` is double. Every decoration costs at least one of each scrap it needs. Any value from `10` to `500`. |
| `CatUsesThem` | `true` | On, your cat sits on rugs, chairs, stools and other decorations it fits on, and uses the Christmas cat tree. Off, it leaves them alone. A cat tree that already stands follows this after you load the save again. |

## Interface

| Setting | Default | What it does |
| --- | --- | --- |
| `IconSize` | `100` | How big the pictures on the decoration screen are, in percent. The slider on the screen changes this too. Any value from `75` to `200`. |

## WideWallCabinet

The Wide Wall Cabinet. Its storage size also counts for the wide cabinet on the ground floor of your first home.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `8` | How many slots wide its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `8`. |
| `StorageHeight` | `6` | How many slots high its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `10`. |
| `Materials` | `20005:12, 20004:4` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20005 is Wood Chips and 20004 Scrap Metal. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `35` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## SmallWallCabinet

The Small Wall Cabinet. Its storage size also counts for the three cabinets upstairs in your first home and the one at the neighbor girl's.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `6` | How many slots wide its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `8`. |
| `StorageHeight` | `4` | How many slots high its storage is. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out. Any value from `1` to `10`. |
| `Materials` | `20005:8, 20004:2` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20005 is Wood Chips and 20004 Scrap Metal. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `20` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## WallLight

The Wall Light. It lights up while your home has power.

| Setting | Default | What it does |
| --- | --- | --- |
| `PowerUse` | `1` | How much power it uses while it is on. The game's wall lights use 1. Any value from `1` to `10`. |
| `Materials` | `20002:3, 20004:2, 20003:1` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20002 is Broken Glass, 20004 Scrap Metal and 20003 Waste Plastic. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `15` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## CeilingLamp

The Ceiling Lamp. It lights up while your home has power.

| Setting | Default | What it does |
| --- | --- | --- |
| `PowerUse` | `2` | How much power it uses while it is on. The game's wall lights use 1. Any value from `1` to `10`. |
| `Materials` | `20002:5, 20004:4` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20002 is Broken Glass and 20004 Scrap Metal. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `25` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Rug

The Rug.

| Setting | Default | What it does |
| --- | --- | --- |
| `Materials` | `20003:6, 20001:4` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20003 is Waste Plastic and 20001 Scrap Paper. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `30` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## FramedPicture

The Framed Picture.

| Setting | Default | What it does |
| --- | --- | --- |
| `Materials` | `20001:4, 20005:2` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20001 is Scrap Paper and 20005 Wood Chips. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `20` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## StringLights

The String Lights. They need the Christmas DLC, which is free on Steam. Without it, they don't show on the decoration screen or in the shops, whatever these settings say.

| Setting | Default | What it does |
| --- | --- | --- |
| `Materials` | `20002:4, 20003:3` | What it costs to place the piece from the decoration screen, written as item id:count pairs split by commas. 20002 is Broken Glass and 20003 Waste Plastic. Up to 7 different items and up to 99 of each. If the list has a mistake or an item the game doesn't have, the default is used and `BepInEx\LogOutput.log` says why. |
| `ShopPrice` | `15` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove Home Decor, then load your save. Every package from this mod becomes a package the game has, wherever it is in the save: cabinets become Wardrobe packages, lamps become Electronic Components, the Rug becomes a Yoga Mat Package, and the Framed Picture and String Lights become Collage Photo Frame Packages. Empty cabinets that still hang where they started are taken down, and the old cabinets show on the wall again. Pieces you placed are already saved as furniture the game has (cabinets as Wardrobes, lamps as LED Lights, the Rug as a Yoga Mat, the picture and String Lights as Collage Photo Frames), so nothing in them is lost. The shops stop selling the pieces. Then save, quit and remove `HomeDecor.dll`. `BepInEx\LogOutput.log` lists what was changed. Turning this off again does not change anything back. |
