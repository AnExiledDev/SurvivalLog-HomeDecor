using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>One decoration from another mod. That mod brings the model and the picture.</summary>
/// <param name="Furniture">Its furniture id. It is in saves, so it never changes.</param>
/// <param name="Part">Its name in text keys and in saves, with the mod's name in front. It never changes either.</param>
/// <param name="ResName">The prefab name its furniture row gives. The other mod answers when the game loads it.</param>
/// <param name="WebIcon">Its picture, as the web UI finds it.</param>
/// <param name="Name">Its name. Versions of one piece share it and share a tile.</param>
/// <param name="Version">What tells it apart from the other versions, or null when there is only one.</param>
/// <param name="Materials">What it costs, as "id:count" pairs. Home Decor's CostPercent does not change it.</param>
public sealed record GuestPiece(int Furniture, string Part, string ResName, string WebIcon, Phrase Name, Phrase? Version, DecorTab Tab, DecorSpot Spot, string Materials)
{
    /// <summary>Its description, or null for the line every decoration has.</summary>
    public Phrase? Description { get; init; }

    /// <summary>The buttons it offers (Config_FurnitureFunc).</summary>
    public IReadOnlyList<int> Buttons { get; init; } = Array.Empty<int>();

    /// <summary>Above 0 it is a lamp: it uses this much power, and has the Turn On and Turn Off buttons.</summary>
    public int PowerUse { get; init; }

    internal PieceKind ToKind(string mod)
    {
        var kind = new Decoration(Furniture, Part, Name, Version, Tab, Spot, Materials, CatHeight: 0, IsChristmas: false).ToKind();
        var isLamp = PowerUse > 0;

        return kind with
        {
            Mod = mod,
            Part = Part,
            ResName = ResName,
            WebIcon = WebIcon,
            Description = Description ?? kind.Description,
            SavedAs = isLamp ? PieceRows.LedLight : kind.SavedAs,
            IsLamp = isLamp,
            Functions = (isLamp ? new[] { PieceRows.TurnOn, PieceRows.TurnOff } : Array.Empty<int>()).Concat(Buttons).ToArray(),
            Defaults = kind.Defaults with { PowerUse = PowerUse },
        };
    }
}

/// <summary>
/// The decorations other mods put on the decoration screen. Home Decor writes their rows, takes the scraps for them,
/// places them and saves them as stock furniture, like its own. A mod calls <see cref="Put"/> when it loads, and again
/// when one of its settings changes.
/// </summary>
public static class GuestPieces
{
    /// <summary>Wakes the table writer. The plugin sets it.</summary>
    internal static Action Changed { get; set; } = () => { };

    /// <summary>Puts these pieces on the screen in place of the ones the same mod gave before. Main thread only.</summary>
    /// <param name="mod">The mod's name, for the log.</param>
    /// <exception cref="ArgumentException">An id or a name is taken already. Nothing changes then.</exception>
    public static void Put(string mod, IEnumerable<GuestPiece> pieces)
    {
        PieceRows.SetGuests(mod, pieces.Select(piece => piece.ToKind(mod)).ToList());
        Changed();
    }

    /// <summary>The stock furniture this piece is saved as, or null when no mod added it here.</summary>
    public static int? StockTwin(int furniture) => PieceRows.OfFurniture(furniture) is { IsGuest: true } kind ? kind.SavedAs.Ids.Furniture : null;
}
