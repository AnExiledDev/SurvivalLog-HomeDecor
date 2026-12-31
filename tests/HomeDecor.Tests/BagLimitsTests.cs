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

    // Floor Plan finds the pieces by this class's name and places each on the surface it names. Every piece is listed,
    // also one a setting turns off.
    [Fact]
    public void EveryPieceIsOfferedToFloorPlanWithItsSurface()
    {
        var pieces = FloorPlanPieces.Pieces().ToDictionary(piece => piece.Key, piece => piece.Value);

        Assert.Equal(PieceRows.All.Select(kind => kind.Ids.Furniture), pieces.Keys);
        Assert.Equal("wall", pieces[995003]);
        Assert.Equal("ceiling", pieces[995004]);
        Assert.Equal("floor", pieces[995005]);
        Assert.Equal("wall", pieces[995006]);
        Assert.Equal("wall+ceiling", pieces[995007]);
        Assert.All(PieceRows.All.Where(kind => kind.SavedAs == PieceRows.Wardrobe), kind => Assert.Equal("wall", pieces[kind.Ids.Furniture]));
    }

    // Floor Plan before 0.9.0 writes a log line for every piece marked "top", so it gets only "floor".
    [Fact]
    public void SmallPiecesAreMarkedForFurnitureTopsOnlyWhenFloorPlanKnowsThem()
    {
        var small = PieceRows.All.First(kind => kind.GoesOnTop).Ids.Furniture;

        Assert.Equal("floor+top", FloorPlanPieces.Marked(hasTops: true).Single(piece => piece.Key == small).Value);
        Assert.Equal("floor", FloorPlanPieces.Marked(hasTops: false).Single(piece => piece.Key == small).Value);
        Assert.DoesNotContain(FloorPlanPieces.Marked(hasTops: false), piece => piece.Value.Contains("top"));
    }

    // Without Floor Plan the mod must not load, and 0.8.5 is the oldest version it was made for.
    [Fact]
    public void FloorPlanIsRequired()
    {
        var plugin = File.ReadAllText(Repo.Above("src", "HomeDecor", "Plugin.cs"));

        Assert.Contains("[BepInDependency(FloorPlanGuid, FloorPlanVersion)]", plugin);
        Assert.Contains("FloorPlanGuid = \"com.dev.survivallog.floorplan\"", plugin);
        Assert.Contains("FloorPlanVersion = \">=0.8.5\"", plugin);
    }
}
