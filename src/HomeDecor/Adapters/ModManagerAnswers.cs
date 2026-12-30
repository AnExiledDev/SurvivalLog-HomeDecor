using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate;
using ExiledToolkit.Game;
using HomeDecor.Core;

namespace HomeDecor.Adapters;

/// <summary>
/// The Mod Manager's question about the pieces' Materials lists. The Mod Manager finds this class by its
/// name, so neither mod needs the other. It asks again after every change, so each answer is worked out afresh from
/// the settings as they stand and the game's item table, the same way the pieces' rows are written. Before that table
/// is loaded, every item counts as known.
/// </summary>
public static class ModManagerAnswers
{
    /// <summary>Each piece's settings as the config holds them now, in the order of <see cref="PieceRows.Crafted"/>.</summary>
    internal static Func<IReadOnlyList<PieceSettings>>? Settings { get; set; }

    public static string Problem(string section, string key) => PieceChoices.Problem(Choices(), section, key, GameLanguage.IsChinese());

    // The Mod Manager asks about each list often, so the answers are kept until a setting or the item table changes.
    private static PieceSettings[] _answeredFor = Array.Empty<PieceSettings>();
    private static IntPtr _answeredTable;
    private static IReadOnlyList<PieceChoice> _answers = Array.Empty<PieceChoice>();

    private static IReadOnlyList<PieceChoice> Choices()
    {
        var settings = (Settings?.Invoke() ?? PieceRows.Crafted.Select(kind => kind.Defaults).ToList()).ToArray();
        var items = GameSingleton.Existing<ConfigManager>()?._Config_Item_Dict;
        var table = items?.Pointer ?? IntPtr.Zero;

        if (_answers.Count > 0 && table == _answeredTable && settings.SequenceEqual(_answeredFor)) return _answers;

        Func<int, bool> isItem = items != null && items.Count > 0 ? items.ContainsKey : _ => true;

        _answers = PieceChoices.Of(settings, isItem);
        _answeredFor = settings;
        _answeredTable = table;

        return _answers;
    }
}
