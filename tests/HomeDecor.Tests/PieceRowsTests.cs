using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

public class PieceRowsTests
{
    public static IEnumerable<object[]> Parts => PieceRows.All.Select(kind => new object[] { kind.Part });

    public static IEnumerable<object[]> CraftedParts => PieceRows.Crafted.Select(kind => new object[] { kind.Part });

    public static IEnumerable<object[]> BuiltInParts => PieceRows.BuiltIns.Select(kind => new object[] { kind.Part });

    public static IEnumerable<object[]> BagParts => PieceRows.All.Where(kind => kind.HasBag).Select(kind => new object[] { kind.Part });

    private static PieceKind Kind(string part) => PieceRows.All.Single(kind => kind.Part == part);

    private static PiecePlan Plan(PieceKind kind, PieceSettings? settings = null, (int, int)? bag = null)
    {
        var used = settings ?? kind.SettingsFrom.Defaults;

        return PieceRows.Plan(kind, MaterialList.Standard(kind.SettingsFrom.Defaults.Materials), used, bag ?? (used.BagWidth, used.BagHeight));
    }

    private static RowPlan Row(PiecePlan plan, Table table, int id) => plan.Rows.Single(row => row.Table == table && row.Id == id);

    private static object Field(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    private static RowPlan Furniture(PieceKind kind, PieceSettings? settings = null) => Row(Plan(kind, settings), Table.Furniture, kind.Ids.Furniture);

    [Fact]
    public void TheIdsAreTheOnesHandedOut()
    {
        Assert.Equal(new[] { 995001, 995002, 995003, 995004, 995005, 995006, 995007 }, PieceRows.Crafted.Select(kind => kind.Ids.Furniture));
        Assert.Equal(new[] { 995001, 995002, 995003, 995004, 995005, 995006, 995007 }, PieceRows.Crafted.Select(kind => kind.Ids.Item));
        Assert.Equal(new[] { 99501, 99502, 99503, 99504, 99505, 99506, 99507 }, PieceRows.Crafted.Select(kind => kind.Ids.Recipe));
        Assert.Equal(new[] { 100995001, 100995002, 100995003, 100995004, 100995005, 100995006, 100995007 }, PieceRows.Crafted.Select(kind => kind.Ids.Action));
        Assert.Equal(new[] { 995003, 995004, 995005, 995006, 995007 }, new[] { PieceRows.WallLight, PieceRows.CeilingLamp, PieceRows.Rug, PieceRows.FramedPicture, PieceRows.StringLights }.Select(kind => kind.Ids.Furniture));
        Assert.Equal(new[] { 995101, 995102, 995103, 995104, 995105 }, PieceRows.BuiltIns.Select(kind => kind.Ids.Furniture));
        Assert.All(PieceRows.All, kind =>
        {
            Assert.InRange(kind.Ids.Furniture, 995000, 995999);

            if (!kind.IsCrafted) return;

            Assert.InRange(kind.Ids.Item, 995000, 995999);
            Assert.InRange(kind.Ids.Recipe, 99500, 99599);
            Assert.True(kind.Ids.Action >= 100995000 && kind.Ids.Effect >= 100995000);
        });
    }

    [Fact]
    public void EachPieceShowsTheCabinetItWasAskedFor()
    {
        Assert.Equal("P_Cupboard_003_S1_M03", PieceRows.WideWallCabinet.Model);
        Assert.Equal("P_Cabinet_014_S1_M01", PieceRows.SmallWallCabinet.Model);
        Assert.Equal((8, 6), (PieceRows.WideWallCabinet.Defaults.BagWidth, PieceRows.WideWallCabinet.Defaults.BagHeight));
        Assert.Equal((6, 4), (PieceRows.SmallWallCabinet.Defaults.BagWidth, PieceRows.SmallWallCabinet.Defaults.BagHeight));
        Assert.All(PieceRows.BuiltIns, kind => Assert.Equal(kind.Scenery!.Model, kind.Model));
    }

    [Fact]
    public void EachNewPieceShowsTheModelItWasAskedFor()
    {
        Assert.Equal("P_WallLight_003_S1_M01", PieceRows.WallLight.Model);
        Assert.Equal("P_ChandelierLight_001_S1_M01", PieceRows.CeilingLamp.Model);
        Assert.Equal("P_Carpet_012_S1_M01", PieceRows.Rug.Model);
        Assert.Equal("P_WallPictures_006_S1_M01", PieceRows.FramedPicture.Model);
        Assert.Equal("P_XmasM3D_TreeLightsDeco01_Broken", PieceRows.StringLights.Model);
    }

    // Floor Plan places a piece by its surface. Without Floor Plan, the slot type picks the stock spots it fits.
    [Fact]
    public void EachPieceGoesOnItsSurfaceAndFitsAStockSpot()
    {
        Assert.Equal(new[] { Surface.Wall, Surface.Wall, Surface.Wall, Surface.Ceiling, Surface.Floor, Surface.Wall, Surface.WallAndCeiling }, PieceRows.Crafted.Select(kind => kind.Surface));
        Assert.All(PieceRows.BuiltIns, kind => Assert.Equal(Surface.Wall, kind.Surface));
        Assert.All(PieceRows.All.Where(kind => kind != PieceRows.Rug), kind => Assert.Equal(PieceRows.WallSlot, Field(Furniture(kind), "SlotType")));
        Assert.Equal(PieceRows.FloorSlot, Field(Furniture(PieceRows.Rug), "SlotType"));
    }

    // A save without the mod holds the stock piece instead. One with a guidance row would stop the game setting down
    // its own copy of that piece in a home.
    [Theory]
    [InlineData("WideWallCabinet", 10004)]
    [InlineData("SmallWallCabinet", 10004)]
    [InlineData("HomeGroundCabinet", 10004)]
    [InlineData("WallLight", 64000)]
    [InlineData("CeilingLamp", 64000)]
    [InlineData("Rug", 70005)]
    [InlineData("FramedPicture", 9310)]
    [InlineData("StringLights", 9310)]
    public void EachPieceIsSavedAsAStockPieceWithNoGuidanceRow(string part, int twin)
    {
        Assert.Equal(twin, Kind(part).SavedAs.Ids.Furniture);
    }

    // People must be able to walk over the rug, and it is only a decoration. The Yoga Mat it is copied from lets people
    // do yoga on it, and a mat or bed row lets them sleep or rest.
    [Fact]
    public void TheRugOffersNothingToDoOnIt()
    {
        var functions = (int[])Field(Furniture(PieceRows.Rug), "FurnitureFunc");
        var sleepOrYoga = new[] { 2, 4, 9, 35, 51, 300, 304, 314, 400, 1105, 1708, 1709, 1714, 1800, 1801, 1842, 48709, 48750 };

        Assert.Empty(functions);
        Assert.Empty(functions.Intersect(sleepOrYoga));
        Assert.True(PieceRows.Rug.IsWalkedOver);
        Assert.False(Placement.KeepsObstacle(PieceRows.Rug));
    }

    [Fact]
    public void ThePictureAndStringLightsOfferNothingToDo()
    {
        Assert.Empty((int[])Field(Furniture(PieceRows.FramedPicture), "FurnitureFunc"));
        Assert.Empty((int[])Field(Furniture(PieceRows.StringLights), "FurnitureFunc"));
    }

    // A lamp is turned on and off with the stock lamp buttons, and the game takes its power every tick.
    [Theory]
    [InlineData("WallLight")]
    [InlineData("CeilingLamp")]
    public void ALampUsesPowerAndHasTheSwitch(string part)
    {
        var kind = Kind(part);
        var furniture = Furniture(kind, kind.Defaults with { PowerUse = 5 });

        Assert.True(kind.IsLamp);
        Assert.Equal(new[] { PieceRows.TurnOn, PieceRows.TurnOff }, (int[])Field(furniture, "FurnitureFunc"));
        Assert.Equal((true, PieceRows.UsesPower, 5), ((bool)Field(furniture, "IsElectrical"), (int)Field(furniture, "ElectricalType"), (int)Field(furniture, "PowerCost")));
        Assert.Equal(PieceRows.LampBase, kind.ModelBase);
    }

    [Fact]
    public void OnlyTheLampsUsePower()
    {
        Assert.Equal(new[] { PieceRows.WallLight, PieceRows.CeilingLamp }, PieceRows.All.Where(kind => kind.IsLamp));
        Assert.All(PieceRows.All.Where(kind => !kind.IsLamp), kind => Assert.DoesNotContain(Furniture(kind).Fields, field => field.Name == "PowerCost"));
        Assert.Equal((1, 2), (PieceRows.WallLight.Defaults.PowerUse, PieceRows.CeilingLamp.Defaults.PowerUse));
    }

    // The stock rows the new pieces copy name a work spot in their model ("Pos"), which the mod's model does not have.
    [Fact]
    public void PeopleWorkAtTheNewPiecesThemselves()
    {
        Assert.All(PieceRows.All.Where(kind => kind.SavedAs != PieceRows.Wardrobe), kind => Assert.Equal("", Field(Furniture(kind), "ActionPos")));
        Assert.All(PieceRows.All.Where(kind => kind.SavedAs == PieceRows.Wardrobe), kind => Assert.DoesNotContain(Furniture(kind).Fields, field => field.Name == "ActionPos"));
    }

    // The String Lights use the Christmas DLC's model. Without the DLC they are not offered, but placed ones still load.
    [Fact]
    public void TheStringLightsAreOfferedOnlyWithTheChristmasDlc()
    {
        Assert.False(PieceRows.IsOffered(PieceRows.StringLights, _ => false));
        Assert.True(PieceRows.IsOffered(PieceRows.StringLights, dlc => dlc == PieceRows.ChristmasDlc));
        Assert.False(PieceRows.IsOffered(PieceRows.StringLights, dlc => dlc != PieceRows.ChristmasDlc));
        Assert.All(PieceRows.All.Where(kind => kind != PieceRows.StringLights), kind => Assert.True(PieceRows.IsOffered(kind, _ => false)));
    }

    [Fact]
    public void APieceNotOfferedKeepsItsPackageAndFurnitureButHasNoRecipe()
    {
        var kind = PieceRows.StringLights;
        var plan = PieceRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults, (0, 0), isOffered: false);

        Assert.DoesNotContain(plan.Rows, row => row.Table == Table.Recipe);
        Assert.Single(plan.Rows, row => row.Table == Table.Item && row.Id == kind.Ids.Item);
        Assert.Single(plan.Rows, row => row.Table == Table.Furniture && row.Id == kind.Ids.Furniture);
        Assert.Contains(Plan(kind).Rows, row => row.Table == Table.Recipe);
    }

    // A model that cannot be loaded shows the picture instead, so a String Lights piece never turns invisible.
    [Fact]
    public void TheStringLightsFallBackToThePicture()
    {
        Assert.Equal(PieceRows.FramedPicture.Model, PieceRows.StringLights.FallbackModel);
        Assert.Equal("G_XmasM3D_StringLights", PieceRows.StringLights.MeshName);
    }

    // The game follows recipe -> package -> unpack action -> effect, and package -> furniture. One wrong link makes a
    // recipe that crafts a stock wardrobe.
    [Theory]
    [MemberData(nameof(CraftedParts))]
    public void EveryLinkPointsAtThePiecesOwnRows(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind);
        var item = Row(plan, Table.Item, kind.Ids.Item);
        var action = Row(plan, Table.Action, kind.Ids.Action);

        Assert.Equal(new[] { item.Id }, (int[])Field(Row(plan, Table.Recipe, kind.Ids.Recipe), "ProductID"));
        Assert.Equal(Row(plan, Table.Furniture, kind.Ids.Furniture).Id, Field(item, "TargetFurnitureID"));
        Assert.Equal(action.Id, Field(item, "UseAction"));
        Assert.Equal(Row(plan, Table.Effect, kind.Ids.Effect).Id, Field(action, "EffectConfigID"));
    }

    // A built-in piece is only ever set down by its guidance row. A recipe or package of its own would be a second
    // way to make one.
    [Theory]
    [MemberData(nameof(BuiltInParts))]
    public void ABuiltInPieceHasOnlyItsFurnitureAndStorage(string part)
    {
        var plan = Plan(Kind(part));

        Assert.Equal(new[] { Table.Furniture, Table.Bag }, plan.Rows.Select(row => row.Table));
        Assert.False((bool)Field(Furniture(Kind(part)), "InCodex"));
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EachRowSetsItsOwnIdAndIsNotTheOneItCopies(string part)
    {
        Assert.All(Plan(Kind(part)).Rows, row =>
        {
            Assert.Equal(row.Id, Field(row, "ID"));
            Assert.NotEqual(row.CopyFrom, row.Id);
        });
    }

    // From the Data Dump: the furniture row is the stock piece it is saved as, the package rows are the Wardrobe's.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EachPieceIsCopiedFromItsTwinAndItsPackageFromTheWardrobe(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind);

        Assert.Equal(kind.SavedAs.Ids.Furniture, Row(plan, Table.Furniture, kind.Ids.Furniture).CopyFrom);

        if (kind.HasBag) Assert.Equal(110004, Row(plan, Table.Bag, kind.Ids.Furniture).CopyFrom);

        if (!kind.IsCrafted) return;

        Assert.Equal(14043, Row(plan, Table.Item, kind.Ids.Item).CopyFrom);
        Assert.Equal(339, Row(plan, Table.Recipe, kind.Ids.Recipe).CopyFrom);
    }

    // Workshop mods built with the game's mod kit get ids from 960000 to 969999.
    [Fact]
    public void NoPieceTakesAnIdWorkshopModsUse()
    {
        Assert.All(PieceRows.All, kind =>
        {
            Assert.NotInRange(kind.Ids.Item, 960000, 969999);
            Assert.NotInRange(kind.Ids.Furniture, 960000, 969999);
        });
    }

    [Fact]
    public void NoTwoPiecesShareAnIdInAnyTable()
    {
        var rows = PieceRows.All.SelectMany(kind => Plan(kind).Rows.Concat(kind.IsCrafted ? Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, new[] { 20102 })) : Array.Empty<RowPlan>()))
            .Concat(PieceRows.BuiltIns.Select(PieceRows.GuidancePlan))
            .Select(row => (row.Table, row.Id)).ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
    }

    // Only the cabinets hold things. A bag row for anything else would give it storage the twin does not have.
    [Fact]
    public void OnlyTheCabinetsHaveStorage()
    {
        Assert.All(PieceRows.All, kind => Assert.Equal(kind.SavedAs == PieceRows.Wardrobe, kind.HasBag));
        Assert.All(PieceRows.All.Where(kind => !kind.HasBag), kind =>
        {
            Assert.DoesNotContain(Plan(kind).Rows, row => row.Table == Table.Bag);
            Assert.DoesNotContain(Furniture(kind).Fields, field => field.Name == "BagId");
        });
    }

    [Theory]
    [MemberData(nameof(BagParts))]
    public void TheStorageSizeWrittenIsTheSizeOfThePiecesOwnBag(string part)
    {
        var kind = Kind(part);
        var bag = Row(Plan(kind, bag: (7, 3)), Table.Bag, kind.Ids.Furniture);

        Assert.Equal(new[] { 7, 3 }, (int[])Field(bag, "Size"));
        Assert.Equal(bag.Id, Field(Furniture(kind), "BagId"));
    }

    // Without the mod the piece is a Wardrobe, and what doesn't fit in that one ends up on the floor.
    [Fact]
    public void NoPieceHoldsMoreThanTheWardrobeItIsSavedAs()
    {
        Assert.All(PieceRows.All, kind =>
        {
            Assert.Equal((8, 10), kind.LargestBag);
            Assert.True(kind.SettingsFrom.Defaults.BagWidth <= kind.LargestBag.Width);
            Assert.True(kind.SettingsFrom.Defaults.BagHeight <= kind.LargestBag.Height);
        });
    }

    // A built-in piece follows the settings of the crafted piece it looks like.
    [Fact]
    public void ABuiltInPieceTakesItsNumbersFromThePieceItIsLike()
    {
        Assert.Same(PieceRows.WideWallCabinet, PieceRows.HomeGround.SettingsFrom);
        Assert.All(new[] { PieceRows.HomeUpstairsLeft, PieceRows.HomeUpstairsSide, PieceRows.HomeUpstairsRight, PieceRows.GirlHome }, kind => Assert.Same(PieceRows.SmallWallCabinet, kind.SettingsFrom));
        Assert.All(PieceRows.Crafted, kind => Assert.Same(kind, kind.SettingsFrom));
    }

    [Theory]
    [MemberData(nameof(CraftedParts))]
    public void TheLevelPriceAndMaterialsGoIntoTheRows(string part)
    {
        var kind = Kind(part);
        var plan = PieceRows.Plan(kind, new[] { 20104, 20104, 20210, 20210 }, kind.Defaults with { CraftLevel = 4, ShopPrice = 75 }, (8, 6));
        var recipe = Row(plan, Table.Recipe, kind.Ids.Recipe);
        var furniture = Row(plan, Table.Furniture, kind.Ids.Furniture);

        Assert.Equal((4, 4), ((int)Field(recipe, "show_level"), (int)Field(recipe, "craft_level")));
        Assert.Equal(new[] { 20104, 20104, 20210, 20210 }, (int[])Field(recipe, "MaterialList"));
        Assert.Equal(75, Field(furniture, "FurniturePrice"));
        Assert.Equal(new[] { 20104, 20210 }, (int[])Field(furniture, "RemoveGet"));
    }

    [Fact]
    public void EveryCraftedPieceIsInTheShopsAndAtAWorkbenchLevelThePlayerCanReach()
    {
        Assert.All(PieceRows.Crafted, kind =>
        {
            Assert.True(kind.Defaults.ShopStock > 0);
            Assert.InRange(kind.Defaults.CraftLevel, PieceRows.LowestCraftLevel, PieceRows.TopCraftLevel);
        });
    }

    // Two recipes with one key are filed as one, and only one of them shows at the workbench.
    [Fact]
    public void NoTwoDefaultRecipesShareAKey()
    {
        Assert.Equal(PieceRows.Crafted.Count, PieceRows.Crafted.Select(kind => PieceRows.MaterialKey(MaterialList.Standard(kind.Defaults.Materials))).Distinct().Count());
        Assert.Equal(PieceRows.MaterialKey(new[] { 3, 1, 2, 1 }), PieceRows.MaterialKey(new[] { 1, 1, 2, 3 }));
        Assert.NotEqual(PieceRows.MaterialKey(new[] { 1, 2 }), PieceRows.MaterialKey(new[] { 1, 2, 2 }));
    }

    // The game shows the key itself when its line is missing, and the _Local fields hold the Chinese text directly.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryTextKeyHasALineAndEachLocalFieldMatchesIt(string part)
    {
        var plan = Plan(Kind(part));
        var texts = plan.Lines.ToDictionary(text => text.Key);

        foreach (var row in plan.Rows)
        foreach (var field in row.Fields.Where(field => field.Name.EndsWith("_Local")))
        {
            var key = (string)Field(row, field.Name[..^"_Local".Length]);

            Assert.True(texts.ContainsKey(key), $"{row.Table}.{field.Name}: no text for {key}");
            Assert.Equal(texts[key].Zh, field.Value);
        }
    }

    // The DLL ships no game pictures: every piece points at an icon the game has. The cabinets use the wall cupboard's.
    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryPieceUsesAStockIcon(string part)
    {
        var kind = Kind(part);

        Assert.Equal(kind.WebIcon, Field(Furniture(kind), "ICON"));
        Assert.StartsWith("../../Res/Furniture/UI_Item_Icon_", kind.WebIcon);

        if (kind.SavedAs == PieceRows.Wardrobe) Assert.Equal(PieceRows.StockIcon, kind.WebIcon);

        if (kind.IsCrafted) Assert.Equal(kind.WebIcon, Field(Row(Plan(kind), Table.Item, kind.Ids.Item), "WebIcon"));
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void RowsCanBeAddedTwiceButNeverOverAGameRow(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind).Rows;
        bool IsStock(Table table, int id) => plan.Any(row => row.Table == table && row.CopyFrom == id);

        Assert.Empty(PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, _ => null));
        Assert.Empty(PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Ours, _ => null));

        Assert.Equal(new[] { $"Furniture {kind.Ids.Furniture} is already used by the game" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) || (table == Table.Furniture && id == kind.Ids.Furniture) ? Slot.Stock : Slot.Empty, _ => null));
        Assert.Equal(new[] { $"Furniture {kind.SavedAs.Ids.Furniture}, the row to copy, is missing" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) && !(table == Table.Furniture && id == kind.SavedAs.Ids.Furniture) ? Slot.Stock : Slot.Empty, _ => null));
    }

    [Fact]
    public void ACraftedPieceWithTheSameMaterialsAsAGameRecipeIsAProblem()
    {
        var plan = Plan(PieceRows.WideWallCabinet).Rows;
        bool IsStock(Table table, int id) => plan.Any(row => row.Table == table && row.CopyFrom == id);

        Assert.Equal(new[] { "Recipe 555 already uses the same materials, so only one of the two could be crafted" },
            PieceRows.Problems(plan, (table, id) => IsStock(table, id) ? Slot.Stock : Slot.Empty, _ => 555));
    }
}
