using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every piece's ids into its
// stock twin's and leave everything else alone (the game's furniture most of all).
public class UninstallTests
{
    private const int Wardrobe = 10004;
    private const int WardrobePackage = 14043;

    [Fact]
    public void EachCabinetAndItsPackageBecomeTheWardrobes()
    {
        Assert.All(PieceRows.Crafted.Where(kind => kind.SavedAs == PieceRows.Wardrobe), kind =>
        {
            Assert.Equal(Wardrobe, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All));
            Assert.Equal(WardrobePackage, Uninstall.StockItem(kind.Ids.Item, PieceRows.All));
        });
    }

    // The lamps have no package of their own in the game, so theirs become Electronic Components.
    [Theory]
    [InlineData("WallLight", 64000, 20210)]
    [InlineData("CeilingLamp", 64000, 20210)]
    [InlineData("Rug", 70005, 14052)]
    [InlineData("FramedPicture", 9310, 14086)]
    [InlineData("StringLights", 9310, 14086)]
    public void EachNewPieceAndItsPackageBecomeItsTwins(string part, int furniture, int package)
    {
        var kind = PieceRows.All.Single(kind => kind.Part == part);

        Assert.Equal(furniture, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All));
        Assert.Equal(package, Uninstall.StockItem(kind.Ids.Item, PieceRows.All));
    }

    [Fact]
    public void BoughtLampsAreRecordedAsLedLights()
    {
        var records = new Dictionary<int, int> { [PieceRows.WallLight.Ids.Furniture] = 3, [PieceRows.CeilingLamp.Ids.Furniture] = 1 };

        Assert.Equal(new[] { (PieceRows.WallLight.Ids.Furniture, 64000, 3), (PieceRows.CeilingLamp.Ids.Furniture, 64000, 1) }, Uninstall.LedgerMoves(records, PieceRows.All));
    }

    [Fact]
    public void EachBuiltInPieceBecomesAWardrobe()
    {
        Assert.All(PieceRows.BuiltIns, kind => Assert.Equal(Wardrobe, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All)));
    }

    [Theory]
    [InlineData(Wardrobe)]
    [InlineData(WardrobePackage)]
    [InlineData(9096)]
    [InlineData(64000)]
    [InlineData(70005)]
    [InlineData(9310)]
    [InlineData(20210)]
    [InlineData(14052)]
    [InlineData(14086)]
    [InlineData(0)]
    public void AnythingElseIsLeftAlone(int id)
    {
        Assert.Null(Uninstall.StockItem(id, PieceRows.All));
        Assert.Null(Uninstall.StockFurniture(id, PieceRows.All));
    }

    [Fact]
    public void BoughtPiecesAreRecordedAsWardrobes()
    {
        var records = new Dictionary<int, int>
        {
            [Wardrobe] = 4,
            [PieceRows.WideWallCabinet.Ids.Furniture] = 2,
            [215] = 1,
            [PieceRows.SmallWallCabinet.Ids.Furniture] = 0,
        };

        var moves = Uninstall.LedgerMoves(records, PieceRows.All);

        Assert.Equal(new[] { (PieceRows.WideWallCabinet.Ids.Furniture, Wardrobe, 2) }, moves);
    }

    [Fact]
    public void EveryCraftedRecipeIsListedOnceAndACabinetWithItsEightColours()
    {
        var recipes = Uninstall.RecipesOf(PieceRows.All).ToList();

        Assert.Equal(2 * 9 + 5, recipes.Count);
        Assert.Equal(recipes.Count, recipes.Distinct().Count());
        Assert.All(PieceRows.Crafted, kind => Assert.Contains(kind.Ids.Recipe, recipes));
    }

    // An empty cabinet at its start spot is taken down, so the old scenery cabinet shows again without the mod.
    [Fact]
    public void AnEmptyBuiltInCabinetAtItsSpotIsTakenDown()
    {
        Assert.Equal(BuiltInFate.Remove, Uninstall.FateOf(isEmpty: true, isAtItsSpot: true));
    }

    // Taking down a full cabinet would lose what is in it, so it stays as a Wardrobe that keeps its things.
    [Fact]
    public void AFilledBuiltInCabinetStays()
    {
        Assert.Equal(BuiltInFate.KeepAsTwin, Uninstall.FateOf(isEmpty: false, isAtItsSpot: true));
    }

    // The player put a moved cabinet somewhere on purpose, so it stays where it is.
    [Fact]
    public void AMovedBuiltInCabinetStays()
    {
        Assert.Equal(BuiltInFate.KeepAsTwin, Uninstall.FateOf(isEmpty: true, isAtItsSpot: false));
        Assert.Equal(BuiltInFate.KeepAsTwin, Uninstall.FateOf(isEmpty: false, isAtItsSpot: false));
    }

    [Fact]
    public void ACabinetStillCountsAsAtItsSpotWhenItSitsWhereTheGamePutIt()
    {
        var kind = PieceRows.HomeUpstairsLeft;
        var put = Placement.NodePoint(kind);

        Assert.True(Placement.IsAtItsSpot(kind, put + new Point(0.05f, 0f, 0f)));
        Assert.False(Placement.IsAtItsSpot(kind, put + new Point(0.5f, 0f, 0f)));
    }
}
