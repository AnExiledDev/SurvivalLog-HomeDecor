using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HomeDecor.Core;

/// <summary>
/// A piece is saved as a stock piece, so a save still loads after the mod is removed (the game cannot
/// create a furniture whose id it does not know). The furniture's save has a name field the game only uses for the
/// player, so the piece writes a marker there saying which piece it is and which ids it swapped; on load with the
/// mod present those ids turn back. Without the mod the marker is ignored and the player has the stock piece.
/// The marker also carries how much of the storage grid the piece's things take up, so the grid can be made big
/// enough for them before they load.
/// </summary>
public static class SaveTwin
{
    /// <summary>What every piece's marker starts with.</summary>
    public const string MarkerStart = "HomeDecor.Piece";

    private const char Placed = 'a';
    private const char Packed = 'b';
    private const char HeldStart = '@';
    private const char HeldSplit = 'x';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public string? Name;

        /// <summary>
        /// The dye colour, 0 for none. The swap never changes it. A piece that takes dyes is saved as a stock piece
        /// that takes the same eight colours, so a dyed piece keeps its colour with or without the mod.
        /// </summary>
        public int DyeSlot;

        /// <summary>The part of the storage grid its things take up. Written by the save, read back on load.</summary>
        public int HeldWidth;
        public int HeldHeight;
    }

    /// <summary>Swaps a piece's ids for its stock twin's and marks them. False when there was nothing of ours to swap.</summary>
    public static bool ToStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var kind in kinds)
        {
            var swapped = "";

            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.SavedAs.Ids.Furniture;
                swapped += Placed;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.SavedAs.Ids.Furniture;
                swapped += Packed;
            }

            if (swapped.Length == 0) continue;

            if (save.HeldWidth > 0 && save.HeldHeight > 0)
                swapped += string.Create(CultureInfo.InvariantCulture, $"{HeldStart}{save.HeldWidth}{HeldSplit}{save.HeldHeight}");

            save.Name = kind.SaveMarker + swapped;

            return true;
        }

        return false;
    }

    /// <summary>
    /// Turns marked stock ids back into the piece's, reads the held size and clears the marker. False when the save is
    /// not a marked piece.
    /// </summary>
    public static bool FromStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (save.Name == null || !save.Name.StartsWith(MarkerStart, StringComparison.Ordinal)) return false;

        var part = PartOf(save.Name);

        foreach (var kind in kinds)
        {
            // Compared first, since a home can hold hundreds of pieces and each marker is a new string.
            if (kind.Part != part || !save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal)) continue;

            var rest = save.Name.Substring(kind.SaveMarker.Length);
            var held = rest.IndexOf(HeldStart);
            var swapped = held >= 0 ? rest.Substring(0, held) : rest;

            if (swapped.IndexOf(Placed) >= 0 && save.AgentConfigId == kind.SavedAs.Ids.Furniture) save.AgentConfigId = kind.Ids.Furniture;

            if (swapped.IndexOf(Packed) >= 0 && save.IsBagFurniture && save.BagFurnitureConfigId == kind.SavedAs.Ids.Furniture) save.BagFurnitureConfigId = kind.Ids.Furniture;

            if (held >= 0 && ReadHeld(rest.Substring(held + 1)) is var (width, height))
            {
                save.HeldWidth = width;
                save.HeldHeight = height;
            }

            save.Name = null;

            return true;
        }

        return false;
    }

    /// <summary>The piece a placed furniture save is, marked as its twin or not, or null for any other furniture.</summary>
    public static PieceKind? PlacedPiece(Fields save, IReadOnlyList<PieceKind> kinds)
    {
        FromStock(ref save, kinds);

        foreach (var kind in kinds)
            if (save.AgentConfigId == kind.Ids.Furniture) return kind;

        return null;
    }

    /// <summary>The name between the marker's start and its colon, or null when there is none.</summary>
    private static string? PartOf(string name)
    {
        var start = MarkerStart.Length + 1;
        var end = name.IndexOf(':');

        return end > start ? name.Substring(start, end - start) : null;
    }

    private static (int Width, int Height)? ReadHeld(string text)
    {
        var parts = text.Split(HeldSplit);

        return parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height)
            && width > 0 && height > 0
                ? (width, height)
                : null;
    }

    /// <summary>
    /// The pieces a save may turn back into: all but <paramref name="skipped"/>, the ones whose rows could not be added.
    /// Those stay the stock pieces they were saved as, because the game cannot create a furniture it has no row for.
    /// </summary>
    public static IReadOnlyList<PieceKind> Loadable(IReadOnlyList<PieceKind> kinds, IReadOnlyCollection<PieceKind> skipped) =>
        skipped.Count == 0 ? kinds : kinds.Where(kind => !skipped.Contains(kind)).ToList();
}
