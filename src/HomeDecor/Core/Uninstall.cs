using System.Collections.Generic;

namespace HomeDecor.Core;

/// <summary>
/// What Uninstall prep turns the pieces' own ids into, so a save made with it on loads cleanly without the mod. A
/// game without the mod drops an item it does not know when it loads, so a package becomes the package of the stock
/// piece it is saved as (all of them take the same room in a bag). A shop stops selling the pieces, and the pre-disaster purchase record counts each one bought as its stock piece.
/// Placed and packed pieces need nothing here: every save already writes them as stock pieces.
/// </summary>
public static class Uninstall
{
    /// <summary>
    /// The stock package a piece's package becomes, or null for any other item. A coloured one keeps
    /// its colour.
    /// </summary>
    public static int? StockItem(int itemId, IReadOnlyList<PieceKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].IsCrafted && kinds[i].Ids.Item == itemId) return kinds[i].SavedAs.Ids.Item;

        return Dyes.OfPackage(itemId, kinds) is var (kind, dye) ? Dyes.StockIds(kind.SavedAs, dye).Item : null;
    }

    /// <summary>The stock piece a piece's furniture id becomes, or null for any other furniture.</summary>
    public static int? StockFurniture(int furnitureId, IReadOnlyList<PieceKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Furniture == furnitureId) return kinds[i].SavedAs.Ids.Furniture;

        return null;
    }

    /// <summary>
    /// The moves that turn the pieces in a purchase record into stock pieces: take <c>Count</c> off
    /// <c>From</c> and add it to <c>To</c>. Records of anything else stay as they are.
    /// </summary>
    public static List<(int From, int To, int Count)> LedgerMoves(IEnumerable<KeyValuePair<int, int>> records, IReadOnlyList<PieceKind> kinds)
    {
        var moves = new List<(int From, int To, int Count)>();

        foreach (var record in records)
            if (record.Value > 0 && StockFurniture(record.Key, kinds) is int stock) moves.Add((record.Key, stock, record.Value));

        return moves;
    }

    /// <summary>Every recipe versions up to 0.2.1 added: each piece's own, and the eight coloured ones of a piece that takes dyes.</summary>
    public static IEnumerable<int> RecipesOf(IReadOnlyList<PieceKind> kinds)
    {
        foreach (var kind in kinds)
        {
            if (!kind.IsCrafted) continue;

            yield return kind.Ids.Recipe;

            if (!kind.HasDyedPackages) continue;

            foreach (var dye in Dyes.All) yield return Dyes.Ids(kind, dye).Recipe;
        }
    }

    /// <summary>
    /// What happens to a built-in piece that stands in its home. An empty one at its own spot is taken away: the game
    /// without the mod shows the scenery cabinet there again. One that was moved or holds things stays, saved as its
    /// stock twin, so nothing in it is lost.
    /// </summary>
    public static BuiltInFate FateOf(bool isEmpty, bool isAtItsSpot) => isEmpty && isAtItsSpot ? BuiltInFate.Remove : BuiltInFate.KeepAsTwin;
}

public enum BuiltInFate
{
    Remove,
    KeepAsTwin,
}
