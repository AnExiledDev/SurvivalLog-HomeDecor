using System.Collections.Generic;

namespace HomeDecor.Core;

/// <summary>
/// The pieces another mod may place anywhere, found by this class's name: each furniture id with the surface it goes on
/// ("wall", "floor", "ceiling", "any", or several joined with "+"). It lists every piece, also ones a setting turns
/// off.
/// </summary>
public static class FloorPlanPieces
{
    public static IEnumerable<KeyValuePair<int, string>> Pieces()
    {
        foreach (var kind in PieceRows.All) yield return new KeyValuePair<int, string>(kind.Ids.Furniture, kind.GoesOnTop ? "floor+top" : SurfaceName(kind.Surface));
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
