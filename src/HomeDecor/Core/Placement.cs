namespace HomeDecor.Core;

/// <summary>Where a built-in piece is set down and how its model sits around its pivot.</summary>
public static class Placement
{
    /// <summary>
    /// The map point the game sets the built-in piece down at. The model is moved down by its pivot lift, so the point
    /// is lifted by the same amount and the cabinet shows exactly where the scenery one was.
    /// </summary>
    public static Point NodePoint(PieceKind kind) =>
        (kind.Scenery ?? throw new System.ArgumentException(kind.Name + " is not a built-in piece", nameof(kind))).Pivot + new Point(0f, kind.PivotLift, 0f);

    /// <summary>How far the stock meshes are moved inside the model: down by the pivot lift.</summary>
    public static float MeshOffset(float pivotLift) => -pivotLift;

    /// <summary>
    /// How far to move one mesh taken out of a bigger model so it hangs from the pivot: its top and its back are at
    /// the pivot, and it is centered side to side. A piece sticks out from the wall toward negative z.
    /// </summary>
    public static Point HangOffset(Point min, Point max) => new(-(min.X + max.X) / 2f, -max.Y, -max.Z);

    /// <summary>
    /// How far to move a decoration's meshes so it sits right wherever its own pivot is: on the floor by the middle of
    /// its bottom, on a wall by the middle of its back, and from the ceiling by the middle of its top.
    /// </summary>
    public static Point CentreOffset(Surface surface, Point min, Point max)
    {
        var x = -(min.X + max.X) / 2f;
        var y = -(min.Y + max.Y) / 2f;
        var z = -(min.Z + max.Z) / 2f;

        return surface switch
        {
            Surface.Wall => new Point(x, y, -max.Z),
            Surface.Ceiling => new Point(x, -max.Y, z),
            _ => new Point(x, -min.Y, z),
        };
    }

    /// <summary>The piece still stands at the spot the game first set it down at.</summary>
    public static bool IsAtItsSpot(PieceKind kind, Point position) => position.DistanceTo(NodePoint(kind)) <= SceneryHide.Near;

    /// <summary>
    /// Keeps the NavMeshObstacle the stock prefab carries. A piece on a wall or ceiling hangs above the floor people
    /// walk on, so it must not cut a hole in it. Neither may a rug, which people walk over. Any other piece on the
    /// floor keeps it.
    /// </summary>
    public static bool KeepsObstacle(PieceKind kind) => kind.Surface == Surface.Floor && !kind.IsWalkedOver;
}
