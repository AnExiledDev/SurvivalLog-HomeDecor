using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

public enum Table
{
    Item,
    Furniture,
    Action,
    Effect,
    Bag,
    Guidance,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A text key the rows point at, and the line written under it in each language.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record PiecePlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The pieces and the table rows that make each one. Every package and unpack row is a copy of the game's
/// Wardrobe rows. The furniture row is a copy of the stock piece a save writes it as: the Wardrobe for the cabinets, so
/// they install, store and dye the same way, and a lamp, a mat or a frame for the others.
/// </summary>
public static class PieceRows
{
    /// <summary>The kind of spot a wall piece goes in (Config_SlotType).</summary>
    public const int WallSlot = 4;

    /// <summary>Where the decorations' icons go, inside the game's WebUI folder.</summary>
    public const string WebIconFolder = "Res/Mods/HomeDecor";

    /// <summary>
    /// The Wardrobe. The cabinets are saved as one, and every package row is copied from its rows. It has no guidance
    /// row, so a save that holds one never stops the game from setting down a piece of its own. Its storage is the
    /// largest of the game's cabinets.
    /// </summary>
    public static readonly StockPiece Wardrobe = new(new RowIds(Item: 14043, Furniture: 10004, Recipe: 339, Action: 100014043, Effect: 100014043), DyedItem: 14142, DyedRecipe: 1041, "P_Cabinet_006_S1_M01");

    public const int WardrobeBagRow = 110004;
    public static readonly (int Width, int Height) WardrobeBag = (8, 10);

    /// <summary>
    /// The LED Light, a wall lamp that runs on power. The lamps are saved as one. It has no package of its
    /// own, so their packages are saved as Electronic Components. It has no guidance row.
    /// </summary>
    public static readonly StockPiece LedLight = new(new RowIds(Item: 20210, Furniture: 64000, Recipe: 0, Action: 0, Effect: 0), DyedItem: 0, DyedRecipe: 0, "P_WallLight_002_S1_M02");

    /// <summary>The Yoga Mat. The rug is saved as one. It has no guidance row.</summary>
    public static readonly StockPiece YogaMat = new(new RowIds(Item: 14052, Furniture: 70005, Recipe: 348, Action: 100014052, Effect: 100014052), DyedItem: 0, DyedRecipe: 0, "P_YogaMat_001_S1_M03");

    /// <summary>The Collage Photo Frame. The picture and the string lights are saved as one. It has no guidance row.</summary>
    public static readonly StockPiece PhotoFrame = new(new RowIds(Item: 14086, Furniture: 9310, Recipe: 382, Action: 100014086, Effect: 100014086), DyedItem: 0, DyedRecipe: 0, "P_PhotoFrame");

    /// <summary>The kind of spot a medium floor piece goes in (Config_SlotType).</summary>
    public const int FloorSlot = 2;

    /// <summary>The Christmas DLC (Config_Dlc). It is free on Steam.</summary>
    public const int ChristmasDlc = 1;

    // The furniture functions that turn a lamp on and off (Config_FurnitureFunc).
    public const int TurnOn = 1722;
    public const int TurnOff = 1723;

    /// <summary>ElectricalType 1: the piece uses power from the home's grid.</summary>
    public const int UsesPower = 1;

    /// <summary>The most power a lamp can be set to use.</summary>
    public const int MostPowerUse = 10;

    /// <summary>How long a piece takes to put up, the same as the Wardrobe the cabinets are copied from.</summary>
    public const int InstallTime = 200;

    /// <summary>The game's guidance row the built-in pieces' rows are copied from: a plain one in the girl's home.</summary>
    public const int GuidanceTemplate = 9352;

    /// <summary>ChapterType 2: the home after the disaster. Homes before it keep their scenery.</summary>
    public const int AfterDisaster = 2;

    /// <summary>PosType 1: the piece stands at a named point of the map.</summary>
    public const int AtMapPoint = 1;

    /// <summary>The game's wall cupboard icon, which every piece uses.</summary>
    public const string StockIcon = "../../Res/Furniture/UI_Item_Icon_Furnit_M_831300310.png";

    /// <summary>The pre-disaster shops (Config_ShopFurniture) that sell home furniture.</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15, 16 };

    private const string WideModel = "P_Cupboard_003_S1_M03";
    private const string UpstairsModel = "P_Cupboard_006_S1_M03";
    private const string SmallModel = "P_Cabinet_014_S1_M01";

    /// <summary>P_Cupboard_006 has its pivot at the bottom. Its copy gets one at mid height, half a meter up.</summary>
    public const float UpstairsLift = 0.5f;

    // Ids 995000 to 995999 for items and furniture, 100995000 and up for actions and effects.
    public static readonly PieceKind WideWallCabinet = new()
    {
        Title = Texts.WideWallCabinet.Name,
        Description = Texts.WideWallCabinet.Description,
        Part = "WideWallCabinet",
        Tab = DecorTab.Storage,
        Number = 1,
        Ids = CraftedIds(1),
        ResName = "Mod_HomeDecor_WideWallCabinet",
        Model = WideModel,
        Defaults = new PieceSettings("20005:12, 20004:4", ShopPrice: 35, ShopStock: 2, BagWidth: 8, BagHeight: 6),
    };

    public static readonly PieceKind SmallWallCabinet = new()
    {
        Title = Texts.SmallWallCabinet.Name,
        Description = Texts.SmallWallCabinet.Description,
        Part = "SmallWallCabinet",
        Tab = DecorTab.Storage,
        Number = 2,
        Ids = CraftedIds(2),
        ResName = "Mod_HomeDecor_SmallWallCabinet",
        Model = SmallModel,
        Defaults = new PieceSettings("20005:8, 20004:2", ShopPrice: 20, ShopStock: 2, BagWidth: 6, BagHeight: 4),
    };

    /// <summary>The stock wall light. Both lamps are built on it, for its light and the switch that turns it on and off.</summary>
    public const string LampBase = "P_WallLight_003_S1_M01";

    private const string PictureModel = "P_WallPictures_006_S1_M01";

    public static readonly PieceKind WallLight = new()
    {
        Title = Texts.WallLight.Name,
        Description = Texts.WallLight.Description,
        Part = "WallLight",
        Tab = DecorTab.Lights,
        Number = 3,
        Ids = CraftedIds(3),
        SavedAs = LedLight,
        ResName = "Mod_HomeDecor_WallLight",
        Model = LampBase,
        ModelBase = LampBase,
        CanDye = false,
        IsLamp = true,
        Functions = new[] { TurnOn, TurnOff },
        WebIcon = "../../Res/Furniture/UI_Item_Icon_bideng.png",
        Defaults = new PieceSettings("20002:3, 20004:2, 20003:1", ShopPrice: 15, ShopStock: 2, PowerUse: 1),
    };

    public static readonly PieceKind CeilingLamp = new()
    {
        Title = Texts.CeilingLamp.Name,
        Description = Texts.CeilingLamp.Description,
        Part = "CeilingLamp",
        Tab = DecorTab.Lights,
        Number = 4,
        Ids = CraftedIds(4),
        SavedAs = LedLight,
        Surface = Surface.Ceiling,
        ResName = "Mod_HomeDecor_CeilingLamp",
        Model = "P_ChandelierLight_001_S1_M01",
        ModelBase = LampBase,
        CanDye = false,
        IsLamp = true,
        Functions = new[] { TurnOn, TurnOff },
        WebIcon = "../../Res/Furniture/UI_Item_Icon_dengguan.png",
        Defaults = new PieceSettings("20002:5, 20004:4", ShopPrice: 25, ShopStock: 2, PowerUse: 2),
    };

    public static readonly PieceKind Rug = new()
    {
        Title = Texts.Rug.Name,
        Description = Texts.Rug.Description,
        Part = "Rug",
        Tab = DecorTab.Floor,
        Number = 5,
        Ids = CraftedIds(5),
        SavedAs = YogaMat,
        SlotType = FloorSlot,
        Surface = Surface.Floor,
        ResName = "Mod_HomeDecor_Rug",
        Model = "P_Carpet_012_S1_M01",
        CanDye = false,
        IsWalkedOver = true,
        // Only a decoration: the Yoga Mat's row it is copied from would let people do yoga on it.
        Functions = Array.Empty<int>(),
        WebIcon = "../../Res/Furniture/UI_Item_Icon_yujiadian.png",
        CatHeight = 0.05f,
        Defaults = new PieceSettings("20003:6, 20001:4", ShopPrice: 30, ShopStock: 2),
    };

    public static readonly PieceKind FramedPicture = new()
    {
        Title = Texts.FramedPicture.Name,
        Description = Texts.FramedPicture.Description,
        Part = "FramedPicture",
        Tab = DecorTab.Wall,
        Number = 6,
        Ids = CraftedIds(6),
        SavedAs = PhotoFrame,
        ResName = "Mod_HomeDecor_FramedPicture",
        Model = PictureModel,
        CanDye = false,
        Functions = Array.Empty<int>(),
        WebIcon = "../../Res/Furniture/UI_Item_Icon_biaokuanghua.png",
        Defaults = new PieceSettings("20001:4, 20005:2", ShopPrice: 20, ShopStock: 2),
    };

    public static readonly PieceKind StringLights = new()
    {
        Title = Texts.StringLights.Name,
        Description = Texts.StringLights.Description,
        Part = "StringLights",
        Tab = DecorTab.Christmas,
        Number = 7,
        Ids = CraftedIds(7),
        SavedAs = PhotoFrame,
        Surface = Surface.WallAndCeiling,
        ResName = "Mod_HomeDecor_StringLights",
        // The Damaged Christmas Tree. Of its parts only the string of lights is shown.
        Model = "P_XmasM3D_TreeLightsDeco01_Broken",
        MeshName = "G_XmasM3D_StringLights",
        FallbackModel = PictureModel,
        CanDye = false,
        Functions = Array.Empty<int>(),
        Dlc = ChristmasDlc,
        WebIcon = "../../Res/Furniture/UI_Item_Icon_LED.png",
        Defaults = new PieceSettings("20002:4, 20003:3", ShopPrice: 15, ShopStock: 2),
    };

    public static readonly PieceKind HomeGround = BuiltIn(995101, "HomeGroundCabinet", WideWallCabinet, WideWallCabinet.ResName, WideModel, 0f,
        new ScenerySpot(WideModel, new Point(-21.419f, 2.555f, 19.276f), 0f, MapPoint: 1, Home: 1));

    public static readonly PieceKind HomeUpstairsLeft = BuiltIn(995102, "HomeUpstairsCabinet1", SmallWallCabinet, "Mod_HomeDecor_UpstairsCabinet", UpstairsModel, UpstairsLift,
        new ScenerySpot(UpstairsModel, new Point(-40.306f, 6.799f, 21.767f), 0f, MapPoint: 102, Home: 1));

    public static readonly PieceKind HomeUpstairsSide = BuiltIn(995103, "HomeUpstairsCabinet2", SmallWallCabinet, "Mod_HomeDecor_UpstairsCabinet", UpstairsModel, UpstairsLift,
        new ScenerySpot(UpstairsModel, new Point(-41.393f, 6.817f, 18.855f), 270f, MapPoint: 102, Home: 1));

    public static readonly PieceKind HomeUpstairsRight = BuiltIn(995104, "HomeUpstairsCabinet3", SmallWallCabinet, "Mod_HomeDecor_UpstairsCabinet", UpstairsModel, UpstairsLift,
        new ScenerySpot(UpstairsModel, new Point(-39.295f, 6.799f, 21.767f), 0f, MapPoint: 102, Home: 1));

    public static readonly PieceKind GirlHome = BuiltIn(995105, "GirlHomeCabinet", SmallWallCabinet, SmallWallCabinet.ResName, SmallModel, 0f,
        new ScenerySpot(SmallModel, new Point(-12.655f, 2.0f, 19.414f), 0f, MapPoint: 1, Home: 2));

    public static readonly IReadOnlyList<PieceKind> Crafted = new[] { WideWallCabinet, SmallWallCabinet, WallLight, CeilingLamp, Rug, FramedPicture, StringLights };

    public static readonly IReadOnlyList<PieceKind> BuiltIns = new[] { HomeGround, HomeUpstairsLeft, HomeUpstairsSide, HomeUpstairsRight, GirlHome };

    /// <summary>The pieces that are only decoration. They share their settings.</summary>
    public static readonly IReadOnlyList<PieceKind> Decorations = DecorationRows.All.Select(row => row.ToKind()).ToArray();

    /// <summary>The pieces Home Decor itself adds.</summary>
    public static readonly IReadOnlyList<PieceKind> Own = Crafted.Concat(BuiltIns).Concat(Decorations).ToArray();

    /// <summary>The decorations other mods added (see <see cref="GuestPieces"/>).</summary>
    public static IReadOnlyList<PieceKind> Guests { get; private set; } = Array.Empty<PieceKind>();

    /// <summary>Home Decor's own pieces, then those of other mods.</summary>
    public static IReadOnlyList<PieceKind> All { get; private set; } = Own;

    /// <summary>The pieces that take dyes.</summary>
    public static readonly IReadOnlyList<PieceKind> Dyeable = Own.Where(kind => kind.CanDye).ToArray();

    private static Dictionary<int, PieceKind> _byFurniture = Own.ToDictionary(kind => kind.Ids.Furniture);

    /// <summary>The models Home Decor builds, each once. Pieces from other mods bring their own. Two pieces with the same made-up name share one model.</summary>
    public static IReadOnlyList<PieceLook> Models =>
        Own.Select(PieceLook.Of).Distinct().ToList();

    /// <summary>Swaps the pieces one other mod added for these.</summary>
    /// <exception cref="ArgumentException">Two pieces would share an id or a name. Nothing changes then.</exception>
    public static void SetGuests(string mod, IReadOnlyList<PieceKind> kinds)
    {
        var guests = Guests.Where(kind => kind.Mod != mod).Concat(kinds).ToArray();
        var all = Own.Concat(guests).ToArray();

        foreach (var kind in kinds)
        {
            if (all.Count(other => other.Ids.Furniture == kind.Ids.Furniture) > 1) throw new ArgumentException($"furniture {kind.Ids.Furniture} from {mod} is already used", nameof(kinds));

            // A save finds the piece again by this name.
            if (all.Count(other => other.Part == kind.Part) > 1) throw new ArgumentException($"the name {kind.Part} from {mod} is already used", nameof(kinds));
        }

        _byFurniture = all.ToDictionary(kind => kind.Ids.Furniture);
        Guests = guests;
        All = all;
    }

    /// <summary>The piece with this furniture id, or null for any other furniture.</summary>
    public static PieceKind? OfFurniture(int furniture) => _byFurniture.TryGetValue(furniture, out var kind) ? kind : null;

    /// <summary>
    /// Whether a furniture save with these ids is one of the pieces, standing or packed. A save checks this before it
    /// reads anything else, since a home holds far more stock things than pieces.
    /// </summary>
    public static bool HasPiece(int agentConfigId, bool isBagFurniture, int bagFurnitureConfigId) =>
        _byFurniture.ContainsKey(agentConfigId) || (isBagFurniture && _byFurniture.ContainsKey(bagFurnitureConfigId));

    private static RowIds CraftedIds(int number) => new(Item: 995000 + number, Furniture: 995000 + number, Recipe: 99500 + number, Action: 100995000 + number, Effect: 100995000 + number);

    private static PieceKind BuiltIn(int id, string part, PieceKind like, string resName, string model, float lift, ScenerySpot scenery) => new()
    {
        Title = like.Title,
        Description = Texts.BuiltIn.Description,
        Part = part,
        Ids = new RowIds(Item: 0, Furniture: id, Recipe: 0, Action: 0, Effect: 0),
        ResName = resName,
        Model = model,
        PivotLift = lift,
        Like = like,
        Scenery = scenery,
    };

    /// <summary>The name of the map point a built-in piece stands at. The mod adds it to the map's list of points.</summary>
    public static string NodeName(PieceKind kind) => "HomeDecor_" + kind.Part;

    /// <param name="materials">What the piece costs, each id once per scrap. For a built-in piece, that of the piece it is like.</param>
    /// <param name="settings">The numbers to write. For a built-in piece, those of the piece it is like.</param>
    /// <param name="bag">The storage grid to write, already held to what the piece's stored things need.</param>
    /// <param name="returnPercent">How much of its cost it gives back when it is taken down.</param>
    /// <param name="isForCats">The cat may use the decorations.</param>
    public static PiecePlan Plan(PieceKind kind, IReadOnlyList<int> materials, PieceSettings settings, (int Width, int Height) bag, int returnPercent, bool isForCats = true)
    {
        var lines = kind.Lines;

        string Zh(string key) => lines.First(line => line.Key == key).Zh;

        var rows = new List<RowPlan>();

        if (kind.IsCrafted) rows.AddRange(PackageRows(kind, Zh));

        rows.Add(new RowPlan(Table.Furniture, kind.Ids.Furniture, kind.SavedAs.Ids.Furniture, FurnitureFields(kind, settings, MaterialList.GivenBack(materials, returnPercent), isForCats, Zh)));

        if (kind.HasBag)
        {
            rows.Add(new RowPlan(Table.Bag, kind.Ids.Furniture, WardrobeBagRow, new[]
            {
                new RowField("ID", kind.Ids.Furniture),
                new RowField("Name", kind.Key("Name")),
                new RowField("Name_Local", Zh(kind.Key("Name"))),
                new RowField("Size", new[] { bag.Width, bag.Height }),
            }));
        }

        return new PiecePlan(rows, lines);
    }

    private static IEnumerable<RowPlan> PackageRows(PieceKind kind, Func<string, string> zh)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        yield return new RowPlan(Table.Item, ids.Item, kind.Copied.Ids.Item, new[]
        {
            new RowField("ID", ids.Item),
            new RowField("ItemName", package),
            new RowField("ItemName_Local", zh(package)),
            new RowField("TargetFurnitureID", ids.Furniture),
            new RowField("UseAction", ids.Action),
            new RowField("WebIcon", kind.WebIcon),
        });
        yield return new RowPlan(Table.Action, ids.Action, kind.Copied.Ids.Action, new[]
        {
            new RowField("ID", ids.Action),
            new RowField("Name", unpack),
            new RowField("Name_Local", zh(unpack)),
            new RowField("NameDoing", unpacking),
            new RowField("NameDoing_Local", zh(unpacking)),
            new RowField("EffectConfigID", ids.Effect),
            new RowField("WebIcon", kind.WebIcon),
        });
        yield return new RowPlan(Table.Effect, ids.Effect, kind.Copied.Ids.Effect, new[]
        {
            new RowField("ID", ids.Effect),
        });
    }

    private static IReadOnlyList<RowField> FurnitureFields(PieceKind kind, PieceSettings settings, IReadOnlyList<int> givenBack, bool isForCats, Func<string, string> zh)
    {
        var fields = new List<RowField>
        {
            new("ID", kind.Ids.Furniture),
            new("Name", kind.Key("Name")),
            new("Name_Local", zh(kind.Key("Name"))),
            new("Des", kind.Key("Des")),
            new("Des_Local", zh(kind.Key("Des"))),
            new("ResName", kind.ResName),
            new("ICON", kind.WebIcon),
            new("SlotType", kind.SlotType),
            new("FurniturePrice", settings.ShopPrice),
            // The codex lists the crafted pieces. A built-in one looks the same, so it would only show twice.
            new("InCodex", kind.IsCrafted),
            // What taking it down gives back. The copied row would give the Wardrobe's parts.
            new("RemoveGet", givenBack.ToArray()),
        };

        if (kind.HasBag) fields.Add(new RowField("BagId", kind.Ids.Furniture));

        if (kind.Functions is { } functions) fields.Add(new RowField("FurnitureFunc", functions.ToArray()));

        if (kind.SavedAs != Wardrobe)
        {
            // People work at the piece itself. The stock row may name a spot in its own model, which ours lacks.
            fields.Add(new RowField("ActionPos", ""));
            fields.Add(new RowField("InstallTime", InstallTime));
        }

        if (kind.IsDecoration) fields.Add(new RowField("PetFuncType", isForCats && CatSpots.IsCatTree(kind) ? CatSpots.CatTree : 0));

        if (kind.IsLamp)
        {
            // The game reads these every power tick, so a new power use counts at once.
            fields.Add(new RowField("IsElectrical", true));
            fields.Add(new RowField("ElectricalType", UsesPower));
            fields.Add(new RowField("PowerCost", settings.PowerUse));
        }

        return fields;
    }

    /// <summary>Whether a piece can be placed and sold now: it needs no DLC, or the player has the one it needs.</summary>
    public static bool IsOffered(PieceKind kind, Func<int, bool> ownsDlc) => kind.Dlc == 0 || ownsDlc(kind.Dlc);

    /// <summary>
    /// The guidance row that sets a built-in piece down in its home after the disaster, at its own map point. It is a
    /// copy of a plain stock row, so it has no shop, no loot and no items of its own.
    /// </summary>
    public static RowPlan GuidancePlan(PieceKind kind)
    {
        var spot = kind.Scenery ?? throw new ArgumentException(kind.Name + " is not a built-in piece", nameof(kind));

        return new RowPlan(Table.Guidance, kind.Ids.Furniture, GuidanceTemplate, new RowField[]
        {
            new("ID", kind.Ids.Furniture),
            new("IsShow", true),
            new("ChapterType", AfterDisaster),
            new("FurnitureId", kind.Ids.Furniture),
            new("MapPointID", spot.MapPoint),
            new("FuncOpen", true),
            new("IsBagLocked", false),
            new("CanRemove", true),
            new("PosType", AtMapPoint),
            new("PosPoint", NodeName(kind)),
            new("PlayerSelectId", spot.Home),
            new("ShopID", 0),
            new("BuildShopID", 0),
            new("ItemIdList", Array.Empty<int>()),
            new("ItemCountList", Array.Empty<int>()),
            new("PackageID", 0),
            new("IsLootSeed", false),
            new("StopTag", ""),
        });
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a piece missing
    /// its storage is worse than no piece, and a stock row at one of our ids must never be replaced.
    /// </summary>
    public static List<string> Problems(IEnumerable<RowPlan> rows, Func<Table, int, Slot> slotAt)
    {
        var problems = new List<string>();

        foreach (var row in rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");
        }

        return problems;
    }
}
