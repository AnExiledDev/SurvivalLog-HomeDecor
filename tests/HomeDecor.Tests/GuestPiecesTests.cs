using System;
using System.Linq;
using System.Text.Json;
using ExiledToolkit.Kit;
using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// These change the one list of pieces every other test reads, so they never run beside them.
[CollectionDefinition(nameof(GuestPiecesTests), DisableParallelization = true)]
public class GuestPiecesCollection
{
}

[Collection(nameof(GuestPiecesTests))]
public sealed class GuestPiecesTests : IDisposable
{
    private const string Mod = "A Party Mod";

    private static GuestPiece Piece(int furniture = 998001, string part = "Party_Hat", string name = "Party Hat", DecorSpot spot = DecorSpot.Top) =>
        new(furniture, part, "Mod_" + part, "../../Res/Mods/Party/hat.webp", new Phrase(name, "派对帽"), null, DecorTab.NewYear, spot, "20001:2");

    public void Dispose()
    {
        PieceRows.SetGuests(Mod, Array.Empty<PieceKind>());
        PieceRows.SetGuests("Other", Array.Empty<PieceKind>());
    }

    [Fact]
    public void AGuestIsFoundAndCanBePlaced()
    {
        GuestPieces.Put(Mod, new[] { Piece() });

        var kind = PieceRows.OfFurniture(998001);

        Assert.NotNull(kind);
        Assert.True(kind!.IsPlaceable);
        Assert.Equal("Mod_Party_Hat", kind.ResName);
        Assert.Contains(kind, PieceRows.All);
    }

    // A guest is saved as its stock twin too, so the save check finds it from the moment its mod adds it.
    [Fact]
    public void TheSaveCheckFollowsTheGuests()
    {
        Assert.False(PieceRows.HasPiece(998001, false, 0));

        GuestPieces.Put(Mod, new[] { Piece() });

        Assert.True(PieceRows.HasPiece(998001, false, 0));
        Assert.True(PieceRows.HasPiece(7, true, 998001));

        GuestPieces.Put(Mod, Array.Empty<GuestPiece>());

        Assert.False(PieceRows.HasPiece(998001, false, 0));
    }

    [Fact]
    public void HomeDecorDoesNotBuildTheModelOfAGuest()
    {
        var before = PieceRows.Models.Count;

        GuestPieces.Put(Mod, new[] { Piece() });

        Assert.Equal(before, PieceRows.Models.Count);
        Assert.DoesNotContain(PieceRows.Decorations, kind => kind.IsGuest);
    }

    [Fact]
    public void PuttingAgainReplacesOnlyTheSameModsPieces()
    {
        GuestPieces.Put("Other", new[] { Piece(998500, "Other_Lamp", "Lamp") });
        GuestPieces.Put(Mod, new[] { Piece(), Piece(998002, "Party_Horn", "Horn") });
        GuestPieces.Put(Mod, new[] { Piece(998002, "Party_Horn", "Horn") });

        Assert.Null(PieceRows.OfFurniture(998001));
        Assert.Equal(new[] { 998002, 998500 }, PieceRows.Guests.Select(kind => kind.Ids.Furniture).OrderBy(id => id));
    }

    [Fact]
    public void ATakenIdOrNameIsRefusedAndChangesNothing()
    {
        GuestPieces.Put(Mod, new[] { Piece() });

        Assert.Throws<ArgumentException>(() => GuestPieces.Put("Other", new[] { Piece(PieceRows.Decorations[0].Ids.Furniture, "Other_A") }));
        Assert.Throws<ArgumentException>(() => GuestPieces.Put("Other", new[] { Piece(998600) }));
        Assert.Equal(998001, Assert.Single(PieceRows.Guests).Ids.Furniture);
    }

    [Fact]
    public void AGuestGetsItsOwnTileEvenWithTheNameOfAnotherPiece()
    {
        var own = PieceRows.Decorations[0];

        GuestPieces.Put(Mod, new[] { Piece(name: own.Title.En) });

        var tiles = DecorItem.Of(PieceRows.All.Where(kind => kind.IsPlaceable), _ => new[] { 20001, 1 }, false);

        Assert.Contains(tiles, tile => tile.Looks.Count == 1 && tile.Looks[0].Furniture == 998001);
    }

    [Fact]
    public void ALampUsesPowerAndIsSavedAsALamp()
    {
        GuestPieces.Put(Mod, new[] { Piece() with { PowerUse = 5, Buttons = new[] { 998900 } } });

        var kind = PieceRows.OfFurniture(998001)!;

        Assert.True(kind.IsLamp);
        Assert.Equal(5, kind.Defaults.PowerUse);
        Assert.Equal(PieceRows.LedLight, kind.SavedAs);
        Assert.Equal(new[] { PieceRows.TurnOn, PieceRows.TurnOff, 998900 }, kind.Functions);
    }

    [Fact]
    public void TheStockTwinIsOnlyGivenForGuests()
    {
        GuestPieces.Put(Mod, new[] { Piece() });

        Assert.Equal(PieceRows.OfFurniture(998001)!.SavedAs.Ids.Furniture, GuestPieces.StockTwin(998001));
        Assert.Null(GuestPieces.StockTwin(PieceRows.Decorations[0].Ids.Furniture));
        Assert.Null(GuestPieces.StockTwin(1));
    }
}
