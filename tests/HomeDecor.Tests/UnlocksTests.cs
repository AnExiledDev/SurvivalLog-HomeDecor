using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

public class UnlocksTests
{
    private static readonly int[] Ours = { 995001, 995002 };

    [Fact]
    public void AShopGainsEachPieceWithItsStockAndKeepsItsOwnGoods()
    {
        var shop = Unlocks.Shop(new[] { 20001, 20000 }, new[] { 3, 1 }, Ours, new[] { (995002, 2), (995001, 2) });

        Assert.Equal(new[] { 20001, 20000, 995002, 995001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 1, 2, 2 }, shop.Value.Counts);
    }

    [Fact]
    public void AShopListsOnlyThePiecesWithStock()
    {
        Assert.Equal(new[] { (995003, 1), (995001, 2) }, Unlocks.Stocked(new[] { (995003, 1), (995002, 0), (995001, 2) }));
    }

    [Fact]
    public void AShopAlreadyStockedAsSetIsLeftAlone()
    {
        Assert.Null(Unlocks.Shop(new[] { 20001, 995002 }, new[] { 3, 2 }, Ours, new[] { (995002, 2) }));
    }

    [Fact]
    public void ANewStockSettingReplacesThePiecesCount()
    {
        var shop = Unlocks.Shop(new[] { 995002, 20001 }, new[] { 2, 3 }, Ours, new[] { (995002, 5) });

        Assert.Equal(new[] { 20001, 995002 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 5 }, shop.Value.Counts);
    }

    [Fact]
    public void AStockOfNoneTakesThePieceOffTheShelves()
    {
        var shop = Unlocks.Shop(new[] { 20001, 995002 }, new[] { 3, 2 }, Ours, new[] { (995002, 0) });

        Assert.Equal(new[] { 20001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3 }, shop.Value.Counts);
    }

    // A live shop moves by the change in the setting, so pieces already bought stay bought.
    [Theory]
    [InlineData(2, 2, 3, 3)]   // nothing bought: the shop fills to the new setting
    [InlineData(1, 2, 3, 2)]   // one bought: one more than before
    [InlineData(2, 2, 0, 0)]   // off the shelves
    [InlineData(0, 2, 1, 0)]   // sold out and lowered: never below none
    [InlineData(5, 2, 3, 3)]   // more than the setting somehow: never above a full shop
    public void ALiveShopsCountMovesByTheChangeInTheSetting(int current, int before, int after, int expected)
    {
        Assert.Equal(expected, Unlocks.NewStock(current, before, after));
    }
}
