using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using HarmonyLib;
using HomeDecor.Adapters;
using HomeDecor.Core;

namespace HomeDecor;

[BepInPlugin(Guid, "Home Decor", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
[BepInDependency(FloorPlanGuid, FloorPlanVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.homedecor";
    private const string Version = "0.5.2";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.50.0";

    /// <summary>Floor Plan: puts each piece anywhere on the surface it is made for. Small pieces go on furniture from 0.9.0.</summary>
    private const string FloorPlanGuid = "com.dev.survivallog.floorplan";
    private const string FloorPlanVersion = ">=0.8.5";
    private static readonly SemanticVersioning.Version FloorPlanWithTops = new("0.9.0");

    private const string HomeSection = "Home";
    private const string DecorationsSection = "Decorations";

    public override void Load()
    {
        FloorPlanPieces.HasTops = IL2CPPChainloader.Instance.Plugins[FloorPlanGuid].Metadata.Version >= FloorPlanWithTops;

        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Home Decor, then load your save. Every package from this mod turns into a package from the game: cabinets into Wardrobe packages, lamps into Electronic Components, the rug into a Yoga Mat Package, and the picture and string lights into Collage Photo Frame Packages. That covers your bags, storage, the floor and anywhere else in the save. Empty cabinets that still hang where they started are taken down, and the old cabinets show on the wall again. Pieces you placed are already saved as the game's furniture (cabinets as Wardrobes, lamps as LED Lights, the rug as a Yoga Mat, the picture and string lights as Collage Photo Frames), so nothing in them is lost. The other decorations turn into Yoga Mats on the floor and Collage Photo Frames on walls and ceilings. The shops stop selling the pieces. Then save the game, quit, and remove HomeDecor.dll. LogOutput.log lists what was changed. Turning this off again does not change anything back.\n" +
            "移除家居装饰模组之前请先打开此项，然后读取存档。本模组的包裹都会变成游戏里原有的包裹：吊柜变成衣柜包裹，灯变成电器元件，地毯变成瑜伽垫包裹，装饰画和串灯变成拼贴相框包裹。背包、储物、地上以及存档里其他地方的都会处理。还挂在原处的空吊柜会被拆掉，墙上原来的吊柜会重新出现。摆好的家具本来就按游戏里原有的家具保存（吊柜是衣柜，灯是LED照明灯，地毯是瑜伽垫，装饰画和串灯是拼贴相框），里面的东西不会丢。其他装饰品，地上的会变成瑜伽垫，墙上和天花板上的会变成拼贴相框。商店也不再出售这些家具。然后存档、退出游戏，再删除 HomeDecor.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，也不会改回来。");

        _builtInSwap = Config.Bind(HomeSection, "BuiltInCabinets", true,
            "On, the cabinets that hang on your home's walls from the start are real furniture. You can move them, take them down, dye them and store things in them. Off, they are part of the wall again. A cabinet you moved or that holds things stays where it is, and an empty one at its own spot goes back to being part of the wall. Nothing you stored is ever deleted.\n" +
            "打开时，家里墙上原有的吊柜是真正的家具，可以挪动、拆下、染色和存放东西。关闭后，它们又变回墙的一部分。挪动过或放了东西的吊柜会留在原处，还在原处的空吊柜会变回墙的一部分。存放的东西永远不会被删除。");

        var returned = Config.Bind(HomeSection, "MaterialsReturned", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a piece from this mod gives back when you take it back on the decoration screen or take it apart, in percent. 100 gives everything back. 0 gives nothing back.\n" +
            "在装饰界面收回或拆解本模组的家具时，返还多少材料（百分比）。100 表示全部返还，0 表示不返还。",
            new AcceptableValueRange<int>(0, 100)));
        var iconSize = Config.Bind("Interface", "IconSize", IconSizes.Normal, new ConfigDescription(
            "How big the pictures on the decoration screen are, in percent. The slider on the screen changes this too.\n" +
            "装饰界面上图片的大小（百分比）。界面上的滑块也会改这个数值。",
            new AcceptableValueRange<int>(IconSizes.Smallest, IconSizes.Biggest)));

        var cost = Config.Bind(DecorationsSection, "CostPercent", DecorationCost.NormalPercent, new ConfigDescription(
            "How many scraps the decorations cost, in percent. 100 is their normal cost. 50 is half, 200 is double. Every decoration costs at least one of each scrap it needs. The cabinets, lamps, rug, picture and string lights have their own settings below.\n" +
            "装饰品需要多少废料（百分比）。100 是正常价格，50 是一半，200 是两倍。每件装饰品需要的每种废料至少要一个。吊柜、灯、地毯、装饰画和串灯在下面有各自的设置。",
            new AcceptableValueRange<int>(DecorationCost.LeastPercent, DecorationCost.MostPercent)));
        var isForCats = Config.Bind(DecorationsSection, "CatUsesThem", true,
            "On, your cat sits on rugs, chairs, stools and other decorations it fits on, and uses the Christmas cat tree. Off, it leaves them alone.\n" +
            "打开时，猫会坐在地毯、椅子、凳子和其他适合它的装饰品上，也会用圣诞猫爬架。关闭后，它不会去用这些东西。");

        foreach (var kind in PieceRows.Crafted) BindSettings(kind);

        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => PieceRows.Crafted.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the mod's pieces into the game's furniture");
        });
        LiveSettings.Watch(_builtInSwap, BuiltInSwap.Set);
        LiveSettings.Watch(returned, percent =>
        {
            CurrentSettings.SetReturnPercent(percent);
            TableWakes.Wake();
        });
        LiveSettings.Watch(cost, _ => UseDecorations());
        LiveSettings.Watch(isForCats, _ => UseDecorations());

        void UseDecorations()
        {
            CurrentSettings.SetDecorations(cost.Value, isForCats.Value);
            TableWakes.Wake();
        }

        var tables = new PieceTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);

        GuestPieces.Changed = () =>
        {
            CurrentSettings.GuestsChanged();
            TableWakes.Wake();
        };
        SavePatches.Apply(hooks);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        UninstallPrep.Apply(hooks);
        PieceModel.Apply(hooks, message => Log.LogInfo(message));
        PieceIcons.Place();
        BuiltInSwap.Apply(hooks);
        SceneryHider.Apply(hooks);
        SpotClicks.Apply(hooks);

        var decor = new DecorSession(tables, message => Log.LogInfo(message), message => Log.LogWarning(message))
        {
            SaveIconSize = percent => iconSize.Value = percent,
        };

        LiveSettings.Watch(iconSize, decor.UseIconSize);

        PieceTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        BuiltInSwap.Log = message => Log.LogInfo(message);
        SceneryHider.Log = message => Log.LogInfo(message);
        PieceTicker.Check = now =>
        {
            tables.Tick(now);
            UninstallPrep.Tick();
            BuiltInSwap.Tick();
            SceneryHider.Tick();
            decor.Tick();
            PieceIcons.Report(message => Log.LogInfo(message));
        };
        AddComponent<PieceTicker>();
        Log.LogInfo($"Home Decor {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>
    /// One section of settings per crafted piece. Every one applies live: the piece's rows are rewritten when one
    /// changes. The built-in cabinets follow the crafted piece they look like.
    /// </summary>
    private void BindSettings(PieceKind kind)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var width = !kind.HasBag ? null : Config.Bind(section, "StorageWidth", defaults.BagWidth, new ConfigDescription(
            $"How many slots wide the {name}'s storage is. This also counts for the built-in cabinets that look like it. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out.\n" +
            $"{chinese}的储物格有几格宽，家里原有的同款吊柜也一样。吊柜不会比里面的东西小：东西需要更多格子时，会一直保留，直到你把东西拿出来。",
            new AcceptableValueRange<int>(1, kind.LargestBag.Width)));
        var height = !kind.HasBag ? null : Config.Bind(section, "StorageHeight", defaults.BagHeight, new ConfigDescription(
            $"How many slots high the {name}'s storage is. This also counts for the built-in cabinets that look like it. A cabinet never gets smaller than what it holds: if things in it need more room, it keeps that room until you take them out.\n" +
            $"{chinese}的储物格有几格高，家里原有的同款吊柜也一样。吊柜不会比里面的东西小：东西需要更多格子时，会一直保留，直到你把东西拿出来。",
            new AcceptableValueRange<int>(1, kind.LargestBag.Height)));
        var power = !kind.IsLamp ? null : Config.Bind(section, "PowerUse", defaults.PowerUse, new ConfigDescription(
            $"How much power the {name} uses while it is on. The game's wall lights use 1.\n" +
            $"{chinese}开着时用多少电。游戏里的壁灯用 1。",
            new AcceptableValueRange<int>(1, PieceRows.MostPowerUse)));
        var materials = Config.Bind(section, PieceChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What it costs to place the {name} from the decoration screen, written as item id:count pairs split by commas. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list has a mistake or an item the game doesn't have, the default is used and LogOutput.log says why.\n" +
            $"在装饰界面摆放{chinese}所需的材料，写成「物品id:数量」，用逗号隔开。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单写错或物品不存在时会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the furniture shops ask for the {name} before the disaster.\n" +
            $"灾难前家具店卖{chinese}的价格。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many of this piece each furniture shop has for sale before the disaster. 0 takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours.\n" +
            $"灾难前每家家具店有几件{chinese}出售。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the piece.
        PieceSettings Read() => new(materials.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, width?.Value ?? 0, height?.Value ?? 0, power?.Value ?? 0);

        _reads[kind] = Read;

        var watched = new ConfigEntryBase?[] { width, height, power, materials, price, stock, _uninstallPrep }.OfType<ConfigEntryBase>().ToArray();

        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, watched);
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<bool>? _builtInSwap;
    private readonly Dictionary<PieceKind, System.Func<PieceSettings>> _reads = new();
}
