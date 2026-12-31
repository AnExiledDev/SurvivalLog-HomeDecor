using System.Collections.Generic;

namespace HomeDecor.Core;

/// <summary>
/// The pieces another mod may place anywhere, found by this class's name: each furniture id with the surface it goes on
/// ("wall", "floor", "ceiling", "any", or several joined with "+"). It lists every piece, also ones a setting turns
/// off.
/// </summary>
public static class FloorPlanPieces
{
    /// <summary>
    /// Whether the installed Floor Plan knows "top" (0.9.0 and newer). An older one skips the word and writes a log line
    /// for each piece that has it, over 200 every time the game starts.
    /// </summary>
    internal static bool HasTops { get; set; } = true;

    public static IEnumerable<KeyValuePair<int, string>> Pieces() => Marked(HasTops);

    internal static IEnumerable<KeyValuePair<int, string>> Marked(bool hasTops)
    {
        foreach (var kind in PieceRows.All) yield return new KeyValuePair<int, string>(kind.Ids.Furniture, kind.GoesOnTop && hasTops ? "floor+top" : SurfaceName(kind.Surface));
    }

    public static string SurfaceName(Surface surface) => surface switch
    {
        Surface.Wall => "wall",
        Surface.Floor => "floor",
        Surface.Ceiling => "ceiling",
        Surface.WallAndCeiling => "wall+ceiling",
        _ => throw new System.ArgumentOutOfRangeException(nameof(surface), surface, null),
    };
}
