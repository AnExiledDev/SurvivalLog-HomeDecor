using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every piece's ids into the
// Wardrobe's and leave everything else alone (the game's furniture most of all).
public class UninstallTests
{
    private const int Wardrobe = 10004;
    private const int WardrobePackage = 14043;

    [Fact]
    public void EachCraftedPieceAndItsPackageBecomeTheWardrobes()
    {
        Assert.All(PieceRows.Crafted, kind =>
        {
            Assert.Equal(Wardrobe, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All));
            Assert.Equal(WardrobePackage, Uninstall.StockItem(kind.Ids.Item, PieceRows.All));
        });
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
    public void EveryCraftedRecipeIsListedOnceWithItsEightColours()
    {
        var recipes = Uninstall.RecipesOf(PieceRows.All).ToList();

        Assert.Equal(PieceRows.Crafted.Count * 9, recipes.Count);
        Assert.Equal(recipes.Count, recipes.Distinct().Count());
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
