using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using HomeDecor.Core;

namespace HomeDecor.Adapters;

/// <summary>
/// The settings the pieces run on now: one set per crafted piece, in the order of <see cref="PieceRows.Crafted"/>, and
/// the built-in swap switch. A change replaces the whole list and bumps <see cref="Version"/>, so a reader always sees
/// one complete set and the table check sees that something changed.
/// </summary>
internal static class CurrentSettings
{
    private static PieceSettings[] _current = PieceRows.Crafted.Select(kind => kind.Defaults).ToArray();
    private static volatile bool _isSwapOn = true;
    private static volatile int _returnPercent = MaterialList.DefaultReturnPercent;
    private static volatile int _decorationCost = DecorationCost.NormalPercent;
    private static volatile bool _isForCats = true;
    private static int _version;

    public static IReadOnlyList<PieceSettings> Current => _current;

    /// <summary>Whether the built-in cabinets take the place of the scenery ones.</summary>
    public static bool IsSwapOn => _isSwapOn;

    /// <summary>How much of its materials a piece gives back when the player takes it back or takes it apart.</summary>
    public static int ReturnPercent => _returnPercent;

    public static int Version => Volatile.Read(ref _version);

    /// <summary>The settings a piece follows: its own, or those of the crafted piece a built-in one is like.</summary>
    public static PieceSettings Of(PieceKind kind) => kind.IsDecoration ? kind.Defaults : _current[IndexOf(kind.SettingsFrom)];

    public static void Set(PieceKind kind, PieceSettings settings)
    {
        var next = (PieceSettings[])_current.Clone();

        next[IndexOf(kind)] = settings;
        _current = next;
        Interlocked.Increment(ref _version);
    }

    public static void SetSwap(bool isOn)
    {
        _isSwapOn = isOn;
        Interlocked.Increment(ref _version);
    }

    public static void SetReturnPercent(int percent)
    {
        _returnPercent = percent;
        Interlocked.Increment(ref _version);
    }

    /// <summary>What the decorations cost, in percent of their own prices.</summary>
    public static int DecorationCostPercent => _decorationCost;

    /// <summary>What this piece costs, in percent of its own price. A piece from another mod comes with its final price.</summary>
    public static int CostPercentOf(PieceKind kind) => kind.IsGuest ? DecorationCost.NormalPercent : _decorationCost;

    /// <summary>The pieces of another mod changed.</summary>
    public static void GuestsChanged() => Interlocked.Increment(ref _version);

    /// <summary>The cat may sit on the pieces made for it.</summary>
    public static bool IsForCats => _isForCats;

    public static void SetDecorations(int costPercent, bool isForCats)
    {
        _decorationCost = costPercent;
        _isForCats = isForCats;
        Interlocked.Increment(ref _version);
    }

    private static int IndexOf(PieceKind kind)
    {
        for (var i = 0; i < PieceRows.Crafted.Count; i++)
            if (ReferenceEquals(PieceRows.Crafted[i], kind)) return i;

        throw new ArgumentException(kind.Name + " is not one of the crafted pieces", nameof(kind));
    }
}
