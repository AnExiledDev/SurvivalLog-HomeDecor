using System;
using System.Collections.Generic;
using System.Linq;

namespace HomeDecor.Core;

/// <summary>What a decoration costs: its own scraps, times one setting they all share.</summary>
public static class DecorationCost
{
    public const int NormalPercent = 100;
    public const int LeastPercent = 10;
    public const int MostPercent = 500;

    /// <summary>The scraps, each id once per scrap. A kind of scrap never drops below 1 or goes over 99.</summary>
    public static int[] Of(Decoration decoration, int percent) =>
        decoration.Materials.Split(", ").Select(pair => pair.Split(':')).SelectMany(pair =>
            Enumerable.Repeat(int.Parse(pair[0]), Scaled(int.Parse(pair[1]), percent))).ToArray();

    private static int Scaled(int count, int percent) =>
        Math.Clamp((int)Math.Round(count * Math.Clamp(percent, LeastPercent, MostPercent) / 100.0, MidpointRounding.AwayFromZero), 1, 99);
}
