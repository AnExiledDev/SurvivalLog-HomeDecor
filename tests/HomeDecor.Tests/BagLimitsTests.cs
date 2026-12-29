using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

public class BagLimitsTests
{
    private static readonly (int, int) Largest = (8, 10);

    [Fact]
    public void TheSettingIsUsedWhenNothingStoredNeedsMore()
    {
        Assert.Equal((6, 4), BagLimits.Size((6, 4), (3, 2), Largest));
    }

    // A smaller grid would push stored things out of it.
    [Fact]
    public void AGridNeverShrinksBelowWhatItHolds()
    {
        Assert.Equal((7, 5), BagLimits.Size((2, 2), (7, 5), Largest));
        Assert.Equal((6, 5), BagLimits.Size((6, 2), (3, 5), Largest));
    }

    // A save without the mod turns the piece into a Wardrobe. Anything outside the Wardrobe's grid would be lost.
    [Fact]
    public void AGridNeverGrowsPastTheWardrobes()
    {
        Assert.Equal((8, 10), BagLimits.Size((20, 30), (0, 0), Largest));
        Assert.Equal((8, 10), BagLimits.Size((1, 1), (12, 12), Largest));
    }

    [Fact]
    public void AGridIsAtLeastOneCell()
    {
        Assert.Equal((1, 1), BagLimits.Size((0, 0), (0, 0), Largest));
    }

    [Fact]
    public void WhatTheItemsNeedReachesTheFarEdgeOfTheFurthestOne()
    {
        var items = new[] { new StoredItem(0, 0, 2, 2), new StoredItem(5, 1, 2, 3), new StoredItem(1, 3, 1, 1) };

        Assert.Equal((7, 4), BagLimits.Needed(items));
        Assert.Equal((0, 0), BagLimits.Needed(Array.Empty<StoredItem>()));
    }

    [Fact]
    public void AnItemNotInTheGridTakesNoRoom()
    {
        Assert.Equal((2, 2), BagLimits.Needed(new[] { new StoredItem(0, 0, 2, 2), new StoredItem(-1, -1, 9, 9) }));
    }

    // Floor Plan finds the pieces by this class's name and needs every one of them to say "wall".
    [Fact]
    public void EveryPieceIsOfferedToFloorPlanAsAWallPiece()
    {
        var pieces = FloorPlanPieces.Pieces().ToList();

        Assert.Equal(PieceRows.All.Select(kind => kind.Ids.Furniture), pieces.Select(piece => piece.Key));
        Assert.All(pieces, piece => Assert.Equal("wall", piece.Value));
    }
}
