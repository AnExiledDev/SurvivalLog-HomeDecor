using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

public class SaveTwinTests
{
    private const int Wardrobe = 10004;

    private static readonly IReadOnlyList<PieceKind> Kinds = PieceRows.All;

    public static IEnumerable<object[]> Parts => PieceRows.All.Select(kind => new object[] { kind.Part });

    private static PieceKind Kind(string part) => PieceRows.All.Single(kind => kind.Part == part);

    private static SaveTwin.Fields Placed(PieceKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // Without the mod the game must find an id it knows, or the save does not load. No twin has a guidance row,
    // so a save holding one never stops the game setting down a piece of its own.
    [Theory]
    [MemberData(nameof(Parts))]
    public void APlacedPieceIsSavedAsItsTwinAndComesBackAsItself(string part)
    {
        var kind = Kind(part);
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(kind.SavedAs.Ids.Furniture, save.AgentConfigId);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void APackedPieceSwapsItsPackedIdToo(string part)
    {
        var kind = Kind(part);
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, kind.SavedAs.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // A save skips every furniture this says no to, so a piece it missed would be saved with an id the game may not know.
    [Theory]
    [MemberData(nameof(Parts))]
    public void TheSaveCheckFindsEveryPieceStandingOrPacked(string part)
    {
        var id = Kind(part).Ids.Furniture;

        Assert.True(PieceRows.HasPiece(id, false, 0));
        Assert.True(PieceRows.HasPiece(7, true, id));
    }

    // Each furniture it says no to is one ToStock would leave alone too.
    [Fact]
    public void TheSaveCheckSkipsOnlyWhatToStockLeavesAlone()
    {
        var packedId = PieceRows.WideWallCabinet.Ids.Furniture;
        var skipped = new[]
        {
            new SaveTwin.Fields { AgentConfigId = Wardrobe },
            new SaveTwin.Fields { AgentConfigId = 60009, IsBagFurniture = true, BagFurnitureConfigId = Wardrobe },
            new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = false, BagFurnitureConfigId = packedId },
        };

        foreach (var fields in skipped)
        {
            var save = fields;

            Assert.False(PieceRows.HasPiece(save.AgentConfigId, save.IsBagFurniture, save.BagFurnitureConfigId));
            Assert.False(SaveTwin.ToStock(ref save, Kinds));
        }
    }

    // The Wardrobe takes the same eight dyes, so the colour stays as it is with or without the mod.
    [Fact]
    public void ADyedPieceKeepsItsColourBothWays()
    {
        var save = Placed(PieceRows.HomeGround);

        save.DyeSlot = 4;
        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal(4, save.DyeSlot);

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((PieceRows.HomeGround.Ids.Furniture, 4), (save.AgentConfigId, save.DyeSlot));
    }

    // The storage grid has to be made big enough for what it holds before the things load.
    [Fact]
    public void TheSizeOfWhatItHoldsComesBackWithIt()
    {
        var save = Placed(PieceRows.SmallWallCabinet);

        save.HeldWidth = 7;
        save.HeldHeight = 5;
        SaveTwin.ToStock(ref save, Kinds);
        save.HeldWidth = 0;
        save.HeldHeight = 0;
        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, 5), (save.HeldWidth, save.HeldHeight));
    }

    // Many pieces share a twin, so the marker alone says which one comes back.
    [Fact]
    public void NoMarkerIsReadAsAnotherPieces()
    {
        foreach (var kinds in new[] { Kinds, Kinds.Reverse().ToList() })
        foreach (var kind in Kinds)
        {
            var save = new SaveTwin.Fields { AgentConfigId = kind.SavedAs.Ids.Furniture, Name = kind.SaveMarker + "a" };

            Assert.True(SaveTwin.FromStock(ref save, kinds));
            Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        }
    }

    // A real wardrobe has no marker, so loading must never turn it into one of ours.
    [Fact]
    public void ARealWardrobeStaysAWardrobe()
    {
        var save = new SaveTwin.Fields { AgentConfigId = Wardrobe };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(Wardrobe, save.AgentConfigId);
        Assert.Null(save.Name);
        Assert.Null(SaveTwin.PlacedPiece(save, Kinds));
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = PieceRows.WideWallCabinet;
        var save = new SaveTwin.Fields { AgentConfigId = Wardrobe, IsBagFurniture = true, BagFurnitureConfigId = Wardrobe, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((Wardrobe, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        save = new SaveTwin.Fields { AgentConfigId = Wardrobe, IsBagFurniture = true, BagFurnitureConfigId = Wardrobe, Name = kind.SaveMarker + "a" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Ids.Furniture, Wardrobe), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(PieceRows.WideWallCabinet);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((PieceRows.WideWallCabinet.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 60009, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(60009, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Uninstall finds the built-in cabinets in saved chapters, where they are already Wardrobes with a marker.
    [Fact]
    public void ABuiltInCabinetIsFoundMarkedOrNot()
    {
        var marked = Placed(PieceRows.HomeUpstairsSide);

        SaveTwin.ToStock(ref marked, Kinds);

        Assert.Same(PieceRows.HomeUpstairsSide, SaveTwin.PlacedPiece(marked, PieceRows.BuiltIns));
        Assert.Same(PieceRows.HomeUpstairsSide, SaveTwin.PlacedPiece(Placed(PieceRows.HomeUpstairsSide), PieceRows.BuiltIns));
        Assert.Null(SaveTwin.PlacedPiece(Placed(PieceRows.WideWallCabinet), PieceRows.BuiltIns));
        Assert.Equal(Wardrobe, marked.AgentConfigId);
    }

    // A piece whose rows could not be added has no furniture row, and a save holding its id would not load.
    [Fact]
    public void APieceTheGameHasNoRowsForLoadsAsAWardrobe()
    {
        var skipped = PieceRows.GirlHome;
        var save = Placed(skipped);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.False(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { skipped })));
        Assert.Equal(Wardrobe, save.AgentConfigId);
    }

    [Fact]
    public void OneSkippedPieceLeavesTheOthersLoading()
    {
        var kind = PieceRows.SmallWallCabinet;
        var save = Placed(kind);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.True(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { PieceRows.GirlHome })));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
    }

    // The picture and the String Lights are both saved as a Collage Photo Frame, and each must come back as itself.
    [Fact]
    public void TwoPiecesWithOneTwinEachComeBackAsThemselves()
    {
        var picture = Placed(PieceRows.FramedPicture);
        var lights = Placed(PieceRows.StringLights);

        SaveTwin.ToStock(ref picture, Kinds);
        SaveTwin.ToStock(ref lights, Kinds);

        Assert.Equal((9310, 9310), (picture.AgentConfigId, lights.AgentConfigId));

        SaveTwin.FromStock(ref picture, Kinds);
        SaveTwin.FromStock(ref lights, Kinds);

        Assert.Equal((PieceRows.FramedPicture.Ids.Furniture, PieceRows.StringLights.Ids.Furniture), (picture.AgentConfigId, lights.AgentConfigId));
    }

    // A real LED Light, Yoga Mat or Collage Photo Frame has no marker and stays what it is.
    [Theory]
    [InlineData(64000)]
    [InlineData(70005)]
    [InlineData(9310)]
    public void ARealStockTwinStaysItself(int stock)
    {
        var save = new SaveTwin.Fields { AgentConfigId = stock };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(stock, save.AgentConfigId);
        Assert.Null(SaveTwin.PlacedPiece(save, Kinds));
    }
}
