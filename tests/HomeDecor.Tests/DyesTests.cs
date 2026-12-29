using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// The crafting card offers a colour only when a recipe of the plain recipe's materials plus one dye crafts a package of
// the same furniture, so each crafted piece needs those rows, at ids nothing else uses, copied from the Wardrobe's
// package of the same colour.
public class DyesTests
{
    private static readonly int[] Materials = { 20106, 20376, 20362 };

    private static Dictionary<string, object> Fields(RowPlan row) => row.Fields.ToDictionary(field => field.Name, field => field.Value);

    [Fact]
    public void EachColourRecipeIsThePlainMaterialsPlusItsOneDye()
    {
        foreach (var kind in PieceRows.Crafted.Where(kind => kind.HasDyedPackages))
        foreach (var dye in Dyes.All)
        {
            var recipe = Fields(Dyes.Rows(kind, dye, Materials).Single(row => row.Table == Table.Recipe));

            Assert.Equal(Materials.Append(dye.Item), (int[])recipe["MaterialList"]);
            Assert.Equal(new[] { Dyes.Ids(kind, dye).Item }, (int[])recipe["ProductID"]);
        }
    }

    [Fact]
    public void EachColourPackageUnpacksIntoThePlainPieceThroughItsOwnAction()
    {
        foreach (var kind in PieceRows.Crafted.Where(kind => kind.HasDyedPackages))
        foreach (var dye in Dyes.All)
        {
            var ids = Dyes.Ids(kind, dye);
            var rows = Dyes.Rows(kind, dye, Materials);
            var item = Fields(rows.Single(row => row.Table == Table.Item));
            var action = Fields(rows.Single(row => row.Table == Table.Action));

            Assert.Equal(kind.Ids.Furniture, item["TargetFurnitureID"]);
            Assert.Equal(ids.Action, item["UseAction"]);
            Assert.Equal(ids.Effect, action["EffectConfigID"]);
            Assert.NotEqual(kind.Ids.Action, ids.Action);
        }
    }

    [Fact]
    public void TheColourIdsStayInTheModsRanges()
    {
        foreach (var kind in PieceRows.Crafted.Where(kind => kind.HasDyedPackages))
        foreach (var dye in Dyes.All)
        {
            var ids = Dyes.Ids(kind, dye);

            Assert.InRange(ids.Item, 995000, 995999);
            Assert.InRange(ids.Recipe, 99500, 99599);
            Assert.True(ids.Action >= 100995000);
        }
    }

    [Fact]
    public void NoTwoRowsShareAnIdAndNoneTakesThePlainPiecesId()
    {
        var plain = PieceRows.All.SelectMany(kind => new[] { (Table.Item, kind.Ids.Item), (Table.Recipe, kind.Ids.Recipe), (Table.Action, kind.Ids.Action), (Table.Effect, kind.Ids.Effect), (Table.Item, kind.Ids.Furniture) });
        var dyed = PieceRows.Crafted.Where(kind => kind.HasDyedPackages).SelectMany(kind => Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, Materials).Select(row => (row.Table, row.Id)))).ToList();

        Assert.Equal(dyed.Count, dyed.Distinct().Count());
        Assert.Empty(dyed.Intersect(plain));
    }

    // From the Data Dump: recipes 1041 to 1048 make the Wardrobe's packages 14142 to 14149, and 14149 unpacks through
    // action 100014149.
    [Fact]
    public void TheRowsAreCopiedFromTheStockWardrobeOfTheSameColour()
    {
        var sage = Dyes.StockIds(PieceRows.Wardrobe, Dyes.All[0]);
        var ochre = Dyes.StockIds(PieceRows.Wardrobe, Dyes.All[7]);

        Assert.Equal((14142, 1041), (sage.Item, sage.Recipe));
        Assert.Equal((14149, 1048, 100014149), (ochre.Item, ochre.Recipe, ochre.Action));
        Assert.Equal(20370, Dyes.All[7].Item);
    }

    [Fact]
    public void APackageIsNamedForItsColour()
    {
        var lines = Dyes.Lines(PieceRows.SmallWallCabinet, Dyes.All[3]);

        Assert.Equal("Dusk Blue Small Wall Cabinet Package", lines[0].En);
        Assert.Equal("暮蓝" + PieceRows.SmallWallCabinet.Title.Zh + "包裹", lines[0].Zh);
        Assert.Equal("Unpack Dusk Blue Small Wall Cabinet Package", lines[1].En);
    }

    [Fact]
    public void AColourPackageIsFoundFromItsId()
    {
        var ids = Dyes.Ids(PieceRows.WideWallCabinet, Dyes.All[4]);

        Assert.Equal((PieceRows.WideWallCabinet, Dyes.All[4]), Dyes.OfPackage(ids.Item, PieceRows.All));
        Assert.Null(Dyes.OfPackage(PieceRows.WideWallCabinet.Ids.Item, PieceRows.All));
    }

    [Fact]
    public void UninstallTurnsAColourPackageIntoTheWardrobePackageOfThatColour()
    {
        Assert.Equal(14142, Uninstall.StockItem(Dyes.Ids(PieceRows.WideWallCabinet, Dyes.All[0]).Item, PieceRows.All));
        Assert.Equal(14149, Uninstall.StockItem(Dyes.Ids(PieceRows.SmallWallCabinet, Dyes.All[7]).Item, PieceRows.All));
    }

    [Fact]
    public void ADyeInTheMaterialsSettingIsRefused()
    {
        var kind = PieceRows.WideWallCabinet;
        var (materials, problem) = MaterialList.Choose("20106:2, 20366:1", kind, _ => true, _ => null, Array.Empty<(PieceKind, IReadOnlyList<int>, bool)>());

        Assert.NotNull(problem);
        Assert.Equal(MaterialList.Standard(kind.Defaults.Materials), materials);
    }

    [Fact]
    public void TheDefaultMaterialsHoldNoDye()
    {
        foreach (var kind in PieceRows.Crafted) Assert.DoesNotContain(MaterialList.Standard(kind.Defaults.Materials), Dyes.IsDye);
    }

    // The lamps, rug, picture and string lights have no dye colours in their models, so only the cabinets take dyes.
    [Fact]
    public void OnlyTheCabinetsHaveColourPackages()
    {
        Assert.Equal(new[] { PieceRows.WideWallCabinet, PieceRows.SmallWallCabinet }, PieceRows.Crafted.Where(kind => kind.HasDyedPackages));
        Assert.All(PieceRows.Crafted.Where(kind => !kind.HasDyedPackages), kind =>
        {
            Assert.False(kind.CanDye);
            Assert.Null(Dyes.OfPackage(Dyes.Ids(kind, Dyes.All[0]).Item, PieceRows.All));
        });
    }
}
