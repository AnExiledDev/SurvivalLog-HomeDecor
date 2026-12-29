using System;
using System.Collections.Generic;

namespace HomeDecor.Adapters;

/// <summary>
/// How much of each piece's storage grid the save being loaded says its things take up, by furniture id. The save
/// writes it, the load reads it before the items go back in, and the table write keeps each grid at least this big.
/// It is cleared when a new save starts loading.
/// </summary>
internal static class HeldSizes
{
    private static readonly object Lock = new();
    private static Dictionary<int, (int Width, int Height)> _sizes = new();

    public static void Clear()
    {
        lock (Lock) _sizes = new Dictionary<int, (int Width, int Height)>();
    }

    public static void Add(int furniture, int width, int height)
    {
        lock (Lock)
        {
            _sizes.TryGetValue(furniture, out var had);
            _sizes[furniture] = (Math.Max(had.Width, width), Math.Max(had.Height, height));
        }
    }

    public static (int Width, int Height) Of(int furniture)
    {
        lock (Lock) return _sizes.TryGetValue(furniture, out var size) ? size : (0, 0);
    }
}
