using System.Collections.Generic;
using System.Linq;

namespace HomeDecor.Core;

/// <summary>The furniture the cat likes best (Config_Pet.PreferredFurnitureIds), with our pieces added or taken out.</summary>
public static class CatSpots
{
    /// <summary>The cat's row in Config_Pet.</summary>
    public const int Cat = 1;

    /// <summary>What Config_Furniture.PetFuncType says for a cat tree.</summary>
    public const int CatTree = 6;

    /// <summary>Every piece the cat can sit on. The cat tree is not here: its own row already says what it is.</summary>
    public static readonly IReadOnlyList<int> Ids = PieceRows.All.Where(kind => kind.CatHeight > 0 && !IsCatTree(kind)).Select(kind => kind.Ids.Furniture).ToArray();

    public static bool IsCatTree(PieceKind kind) => kind.Decoration?.Model == Decoration.CatTree;

    /// <summary>The list to write, or null when it is right already. Ids that are not ours stay as they are.</summary>
    /// <param name="now">What the row holds.</param>
    /// <param name="wanted">The pieces of ours the cat may use now.</param>
    public static int[]? Preferred(IReadOnlyList<int> now, IReadOnlyCollection<int> wanted)
    {
        var next = now.Where(id => !Ids.Contains(id)).Concat(wanted).ToArray();

        return next.SequenceEqual(now) ? null : next;
    }
}
