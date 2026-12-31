namespace HomeDecor.Core;

/// <summary>
/// One model the mod builds, and everything the build needs to know about it. Two pieces with the same
/// <see cref="ResName"/> have the same look.
/// </summary>
/// <param name="ResName">The made-up prefab name the furniture row gives.</param>
/// <param name="Model">The stock prefab whose meshes it shows.</param>
/// <param name="PivotLift">How far its pivot is lifted.</param>
/// <param name="ModelBase">The stock prefab it is built on.</param>
/// <param name="MeshName">The one mesh of <paramref name="Model"/> it shows, or null for all of them.</param>
/// <param name="FallbackModel">The stock prefab it shows when <paramref name="Model"/> cannot be loaded, or null.</param>
/// <param name="IsLamp">Has a light the game turns on and off.</param>
/// <param name="Surface">Where it goes.</param>
/// <param name="CanDye">Takes the game's eight dyes.</param>
/// <param name="KeepsObstacle">Keeps the NavMeshObstacle of its base, see <see cref="Placement.KeepsObstacle"/>.</param>
/// <param name="IsCentred">The model is moved so its middle is on the pivot and its bottom, back or top touches the floor, wall or ceiling.</param>
/// <param name="CatHeight">How far above the bottom the cat sits, or 0 when it does not use the piece.</param>
public sealed record PieceLook(
    string ResName,
    string Model,
    float PivotLift,
    string ModelBase,
    string? MeshName,
    string? FallbackModel,
    bool IsLamp,
    Surface Surface,
    bool CanDye,
    bool KeepsObstacle,
    bool IsCentred,
    float CatHeight)
{
    public static PieceLook Of(PieceKind kind) =>
        new(kind.ResName, kind.Model, kind.PivotLift, kind.ModelBase, kind.MeshName, kind.FallbackModel, kind.IsLamp, kind.Surface, kind.CanDye, Placement.KeepsObstacle(kind), kind.IsDecoration, kind.CatHeight);
}
