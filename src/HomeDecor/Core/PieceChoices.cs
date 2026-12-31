using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>What one crafted piece costs, from its settings, and why the player's list could not be used.</summary>
public sealed record PieceChoice(PieceKind Kind, int[] Materials, MaterialProblem? MaterialsProblem);

/// <summary>
/// Settles every crafted piece's materials at once, in the order of <see cref="PieceRows.Crafted"/>, for the table
/// rows, the decoration screen and the Mod Manager's questions alike, so both say the same.
/// </summary>
public static class PieceChoices
{
    public const string MaterialsKey = "Materials";

    /// <param name="settings">Each crafted piece's settings, in the order of <see cref="PieceRows.Crafted"/>.</param>
    public static IReadOnlyList<PieceChoice> Of(IReadOnlyList<PieceSettings> settings, Func<int, bool> isItem) =>
        PieceRows.Crafted.Select((kind, i) =>
        {
            var (materials, problem) = MaterialList.Choose(settings[i].Materials, kind, isItem);

            return new PieceChoice(kind, materials, problem);
        }).ToList();

    /// <summary>The materials of a piece as chosen. A built-in piece has those of the crafted piece it is like.</summary>
    /// <param name="costPercent">The setting all decorations share. The other pieces have settings of their own.</param>
    public static int[] MaterialsOf(IReadOnlyList<PieceChoice> choices, PieceKind kind, int costPercent = DecorationCost.NormalPercent) =>
        kind.Decoration is { } decoration ? DecorationCost.Of(decoration, costPercent) : choices.First(choice => choice.Kind == kind.SettingsFrom).Materials;

    /// <summary>Why the piece cannot use the list in this setting, in the player's language, or "" when it can.</summary>
    public static string Problem(IReadOnlyList<PieceChoice> choices, string section, string key, bool isChinese) =>
        key == MaterialsKey && choices.FirstOrDefault(choice => choice.Kind.Section == section) is { } choice
            ? choice.MaterialsProblem?.Reason.Pick(isChinese) ?? ""
            : "";
}
