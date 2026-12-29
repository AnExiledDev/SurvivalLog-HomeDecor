using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>What one crafted piece is made of, from its settings, and why the player's list could not be used.</summary>
public sealed record PieceChoice(PieceKind Kind, int[] Materials, MaterialProblem? MaterialsProblem);

/// <summary>
/// Settles every crafted piece's materials at once, in the order of <see cref="PieceRows.Crafted"/>, for the table
/// rows and for the Mod Manager's questions alike, so both say the same.
/// </summary>
public static class PieceChoices
{
    public const string MaterialsKey = "Materials";

    /// <param name="settings">Each crafted piece's settings, in the order of <see cref="PieceRows.Crafted"/>.</param>
    /// <param name="recipeUsing">The id of a stock recipe made of these materials in any order, or null.</param>
    /// <param name="recipeName">The name of what a stock recipe makes, in both languages, when it can be found.</param>
    public static IReadOnlyList<PieceChoice> Of(IReadOnlyList<PieceSettings> settings, Func<int, bool> isItem, Func<IReadOnlyList<int>, int?> recipeUsing, Func<int, Phrase?>? recipeName = null)
    {
        var chosen = new List<PieceChoice>();
        var kinds = PieceRows.Crafted;

        for (var i = 0; i < kinds.Count; i++)
        {
            var kind = kinds[i];

            // The earlier pieces' materials as chosen, and the later ones' defaults, which each may fall back to.
            var taken = chosen.Select(done => (done.Kind, (IReadOnlyList<int>)done.Materials, false))
                .Concat(kinds.Skip(i + 1).Select(later => (later, (IReadOnlyList<int>)MaterialList.Standard(later.Defaults.Materials), true)));
            var (materials, problem) = MaterialList.Choose(settings[i].Materials, kind, isItem, recipeUsing, taken, recipeName);

            chosen.Add(new PieceChoice(kind, materials, problem));
        }

        return chosen;
    }

    /// <summary>The materials of a piece as chosen. A built-in piece has those of the crafted piece it is like.</summary>
    public static int[] MaterialsOf(IReadOnlyList<PieceChoice> choices, PieceKind kind) =>
        choices.First(choice => choice.Kind == kind.SettingsFrom).Materials;

    /// <summary>Why the piece cannot use the list in this setting, in the player's language, or "" when it can.</summary>
    public static string Problem(IReadOnlyList<PieceChoice> choices, string section, string key, bool isChinese) =>
        key == MaterialsKey && choices.FirstOrDefault(choice => choice.Kind.Section == section) is { } choice
            ? choice.MaterialsProblem?.Reason.Pick(isChinese) ?? ""
            : "";
}
