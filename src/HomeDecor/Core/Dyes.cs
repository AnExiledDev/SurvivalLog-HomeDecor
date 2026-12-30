using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>One of the game's eight dyes: its colour slot (1 to 8), the dye item, and its name as the packages carry it.</summary>
public sealed record Dye(int Slot, int Item, Phrase Name)
{
    /// <summary>The colour the dye shader draws, from <see cref="Paint.GameDyes"/>.</summary>
    public DyeColour Colour => Paint.GameDyes[Slot - 1];
}

/// <summary>
/// The game's eight dyes, which are the looks of a piece that takes them, and the coloured packages that versions up to
/// 0.2.1 crafted. Nothing makes those any more, but their rows stay so one in a save still loads and installs. The rows
/// are copies of the stock piece's coloured rows of the same slot.
/// </summary>
public static class Dyes
{
    public static readonly IReadOnlyList<Dye> All = new Dye[]
    {
        new(1, 20363, Texts.DyeColours.SageGreen),
        new(2, 20364, Texts.DyeColours.Terracotta),
        new(3, 20365, Texts.DyeColours.CreamYellow),
        new(4, 20366, Texts.DyeColours.DuskBlue),
        new(5, 20368, Texts.DyeColours.CherryBlossom),
        new(6, 20367, Texts.DyeColours.OatWhite),
        new(7, 20369, Texts.DyeColours.MistPurple),
        new(8, 20370, Texts.DyeColours.OchreRed),
    };

    /// <summary>
    /// The ids of a crafted piece's coloured rows for one dye. Piece 1 has packages 995201 to 995208 and recipes 99511
    /// to 99518, piece 2 has 995211 to 995218 and 99521 to 99528. The action and effect are 100000000 above the item,
    /// as the game numbers its own. The furniture is the plain piece's.
    /// </summary>
    public static RowIds Ids(PieceKind kind, Dye dye)
    {
        var item = 995190 + 10 * kind.Number + dye.Slot;

        return new RowIds(item, kind.Ids.Furniture, 99500 + 10 * kind.Number + dye.Slot, 100000000 + item, 100000000 + item);
    }

    /// <summary>The stock piece's coloured rows for this dye.</summary>
    public static RowIds StockIds(StockPiece piece, Dye dye)
    {
        var item = piece.DyedItem + dye.Slot - 1;

        return new RowIds(item, piece.Ids.Furniture, piece.DyedRecipe + dye.Slot - 1, 100000000 + item, 100000000 + item);
    }

    /// <summary>The dye a coloured package of any piece is in, with that piece, or null for any other item.</summary>
    public static (PieceKind Kind, Dye Dye)? OfPackage(int item, IReadOnlyList<PieceKind> kinds)
    {
        foreach (var kind in kinds)
        {
            if (!kind.HasDyedPackages) continue;

            foreach (var dye in All)
                if (Ids(kind, dye).Item == item) return (kind, dye);
        }

        return null;
    }

    public static string Key(PieceKind kind, Dye dye, string part) => kind.Key($"{part}_D{dye.Slot}");

    /// <summary>The names the coloured rows point at: "Sage Green Wide Wall Cabinet Package" and its unpack lines.</summary>
    public static IReadOnlyList<Text> Lines(PieceKind kind, Dye dye)
    {
        var package = Texts.DyedPackage.With(dye.Name, kind.Title);

        return new[]
        {
            new Text(Key(kind, dye, "Package"), package),
            new Text(Key(kind, dye, "Unpack"), Texts.Unpack.With(package)),
            new Text(Key(kind, dye, "Unpacking"), Texts.Unpacking.With(package)),
        };
    }

    /// <summary>The three rows of one coloured package: the package, and its unpack action and effect.</summary>
    public static IReadOnlyList<RowPlan> Rows(PieceKind kind, Dye dye)
    {
        var ids = Ids(kind, dye);
        var stock = StockIds(kind.Copied, dye);
        var lines = Lines(kind, dye);

        return new[]
        {
            new RowPlan(Table.Item, ids.Item, stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", lines[0].Key),
                new RowField("ItemName_Local", lines[0].Zh),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", lines[1].Key),
                new RowField("Name_Local", lines[1].Zh),
                new RowField("NameDoing", lines[2].Key),
                new RowField("NameDoing_Local", lines[2].Zh),
                new RowField("WebIcon", kind.WebIcon),
                new RowField("EffectConfigID", ids.Effect),
            }),
            new RowPlan(Table.Effect, ids.Effect, stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
        };
    }
}
