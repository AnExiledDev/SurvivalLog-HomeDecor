using System;

namespace HomeDecor.Core;

/// <summary>Where a built-in piece is, as far as its scenery cabinet cares.</summary>
public enum PieceState
{
    /// <summary>Nowhere in the save: not set down yet, or gone without going on the taken-down list.</summary>
    Absent,

    /// <summary>Stands in a home, at its spot or moved.</summary>
    Standing,

    /// <summary>Packed up and carried in a bag.</summary>
    Packed,

    /// <summary>On the game's list of built-in pieces the player took down.</summary>
    TakenDown,
}

/// <summary>
/// When to hide the scenery cabinet a built-in piece replaces. The scenery hides only on proof the real piece is safe, so
/// the player never sees both and never loses both.
/// </summary>
public static class SceneryHide
{
    /// <summary>How close a scene object's pivot must be to the spot to count as that cabinet, in meters.</summary>
    public const float Near = 0.1f;

    public static PieceState StateOf(bool isStanding, bool isPacked, bool isTakenDown) =>
        isStanding ? PieceState.Standing
        : isPacked ? PieceState.Packed
        : isTakenDown ? PieceState.TakenDown
        : PieceState.Absent;

    /// <param name="areRowsIn">The piece's furniture row went into the game's tables, so the game knows the piece.</param>
    /// <param name="isSwapOn">The built-in swap setting.</param>
    public static bool Hides(PieceState state, bool areRowsIn, bool isSwapOn) => state switch
    {
        // It shows, so the scenery must not, whatever else went wrong.
        PieceState.Standing => true,

        // The player has it and can set it down again, so the wall stays clear for it. It is gone only once it is
        // taken out of the bag, even with the swap off.
        PieceState.Packed => true,

        // Taking it down was the player's choice. With the swap off, or with the piece not in the game's tables, the
        // scenery comes back: the real one is gone either way.
        PieceState.TakenDown => areRowsIn && isSwapOn,

        PieceState.Absent => false,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    /// <summary>A scene object is this scenery cabinet: its name starts with the model's and its pivot is at the spot.</summary>
    public static bool IsTheCabinet(string objectName, Point pivot, ScenerySpot spot) =>
        objectName.StartsWith(spot.Model, StringComparison.Ordinal) && pivot.DistanceTo(spot.Pivot) <= Near;
}
