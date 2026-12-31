using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

/// <summary>The pieces that are only decoration: their rows, what they cost, and which ones the cat uses.</summary>
public class DecorationsTests
{
    private static readonly int[] ScrapIds = { 20001, 20002, 20003, 20004, 20005 };

    private static PiecePlan Plan(PieceKind kind, bool isForCats = true) => PieceRows.Plan(kind, Cost(kind, 100), kind.Defaults, (0, 0), 100, isForCats);

    private static RowPlan Furniture(PieceKind kind, bool isForCats = true) => Plan(kind, isForCats).Rows.Single(row => row.Table == Table.Furniture);

    private static object? Field(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    // A placed piece is told from the others by these, in saves and in the game's tables.
    [Fact]
    public void NoTwoShareAnIdAModelOrAName()
    {
        Assert.Equal(420, PieceRows.Decorations.Count);
        Assert.Distinct(PieceRows.Decorations.Select(kind => kind.Ids.Furniture));
        Assert.Distinct(PieceRows.Decorations.Select(kind => kind.Part));
        Assert.Distinct(PieceRows.Decorations.Select(kind => kind.ResName));
        Assert.Distinct(PieceRows.Decorations.Select(kind => (kind.Title.En, kind.Decoration!.Version?.En)));
        Assert.Distinct(PieceRows.Decorations.Select(kind => (kind.Title.Zh, kind.Decoration!.Version?.Zh)));
    }

    // Saves hold these ids, so a piece added later must not move the others.
    [Theory]
    [InlineData(995300, "P_Bottle_014_S1_M01")]
    [InlineData(995301, "P_Bucket_003_S1_M01")]
    public void AnIdStaysWithItsModel(int id, string model)
    {
        Assert.Equal(model, PieceRows.OfFurniture(id)!.Model);
    }

    [Fact]
    public void TheDoorsAndTheHugeWallAreNotHere()
    {
        Assert.Empty(Which(kind => kind.Model == "P_CatSick_Wall" || kind.Title.En.Contains("Door", StringComparison.Ordinal) && !kind.Title.En.Contains("Doormat", StringComparison.Ordinal)));
    }

    [Fact]
    public void EveryOneCostsOnlyScraps()
    {
        Assert.Empty(Which(kind => Cost(kind, 100).Length == 0 || Cost(kind, 100).Except(ScrapIds).Any()));
    }

    [Theory]
    [InlineData(100, 10, 3)]
    [InlineData(200, 20, 6)]
    [InlineData(50, 5, 2)]
    [InlineData(10, 1, 1)]
    [InlineData(500, 50, 15)]
    [InlineData(9000, 50, 15)]
    public void TheCostSettingScalesEachScrapAndNeverMakesOneFree(int percent, int paper, int metal)
    {
        var cost = DecorationCost.Of(PieceRows.Decorations[0].Decoration! with { Materials = "20001:10, 20004:3" }, percent);

        Assert.Equal((paper, metal, paper + metal), (cost.Count(id => id == 20001), cost.Count(id => id == 20004), cost.Length));
    }

    // Decorations have no package, recipe or shop row, so only their furniture is written.
    [Fact]
    public void EachHasOnlyItsFurnitureAndIsAStockPieceInSaves()
    {
        Assert.Empty(Which(kind => kind.IsCrafted || Plan(kind).Rows.Any(row => row.Table != Table.Furniture)));
        Assert.Empty(Which(kind => kind.SavedAs != (kind.Surface == Surface.Floor ? PieceRows.YogaMat : PieceRows.PhotoFrame)));
    }

    [Fact]
    public void TheCatTreeCountsAsOneAndOnlyWhenTheCatMayUseIt()
    {
        var tree = PieceRows.Decorations.Single(CatSpots.IsCatTree);
        var chair = PieceRows.Decorations.First(kind => kind.CatHeight > 0 && !CatSpots.IsCatTree(kind));

        Assert.Equal(CatSpots.CatTree, Field(Furniture(tree), "PetFuncType"));
        Assert.Equal(0, Field(Furniture(tree, isForCats: false), "PetFuncType"));
        Assert.Equal(0, Field(Furniture(chair), "PetFuncType"));
        Assert.DoesNotContain(tree.Ids.Furniture, CatSpots.Ids);
        Assert.Contains(chair.Ids.Furniture, CatSpots.Ids);
        Assert.Contains(PieceRows.Rug.Ids.Furniture, CatSpots.Ids);
    }

    // Another mod may have put its own furniture on the cat's list.
    [Fact]
    public void TheCatsListKeepsWhatIsNotOurs()
    {
        var ours = CatSpots.Ids[0];

        Assert.Equal(new[] { 7, ours }, CatSpots.Preferred(new[] { 7 }, new[] { ours }));
        Assert.Null(CatSpots.Preferred(new[] { 7, ours }, new[] { ours }));
        Assert.Equal(new[] { 7 }, CatSpots.Preferred(new[] { 7, ours }, Array.Empty<int>()));
        Assert.Null(CatSpots.Preferred(new[] { 7 }, Array.Empty<int>()));
    }

    [Fact]
    public void EveryOneHasItsPictureInTheMod()
    {
        var names = typeof(PieceRows).Assembly.GetManifestResourceNames();

        Assert.Empty(Which(kind => !names.Contains("HomeDecor.icons." + kind.Model + ".webp") || kind.WebIcon != "../../" + PieceRows.WebIconFolder + "/" + kind.Model + ".webp"));
    }

    // The models these fail for. A whole record in a failure message takes xUnit minutes to print.
    private static List<string> Which(Func<PieceKind, bool> isWrong) => PieceRows.Decorations.Where(isWrong).Select(kind => kind.Model).ToList();

    private static int[] Cost(PieceKind kind, int percent) => DecorationCost.Of(kind.Decoration!, percent);
}
