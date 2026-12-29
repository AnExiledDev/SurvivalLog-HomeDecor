using System;
using System.Collections.Generic;

namespace HomeDecor.Core;

/// <summary>One stored item: its top left cell in the grid and its size in cells.</summary>
public readonly record struct StoredItem(int X, int Y, int Width, int Height);

/// <summary>
/// The storage grid to write for a piece. It follows the setting, but never shrinks below what any piece of that kind
/// holds now, and never grows past what its stock twin holds, so a save without the mod keeps every item.
/// </summary>
public static class BagLimits
{
    /// <summary>The smallest grid that fits every one of these items where it sits.</summary>
    public static (int Width, int Height) Needed(IEnumerable<StoredItem> items)
    {
        int width = 0, height = 0;

        foreach (var item in items)
        {
            // An item not placed in the grid takes no room in it.
            if (item.X < 0 || item.Y < 0) continue;

            width = Math.Max(width, item.X + item.Width);
            height = Math.Max(height, item.Y + item.Height);
        }

        return (width, height);
    }

    public static (int Width, int Height) Size((int Width, int Height) setting, (int Width, int Height) needed, (int Width, int Height) largest) =>
        (Side(setting.Width, needed.Width, largest.Width), Side(setting.Height, needed.Height, largest.Height));

    private static int Side(int setting, int needed, int largest) => Math.Clamp(Math.Max(setting, needed), 1, largest);
}
