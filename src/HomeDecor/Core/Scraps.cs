using System;
using System.Collections.Generic;
using System.Linq;

namespace HomeDecor.Core;

/// <summary>So many of one item.</summary>
public readonly record struct Cost(int Item, int Count);

/// <summary>The basic scraps found everywhere, which every piece costs by default, and the sums over what a piece costs.</summary>
public static class Scraps
{
    /// <summary>Scrap Paper, Broken Glass, Waste Plastic, Scrap Metal and Wood Chips.</summary>
    public static readonly IReadOnlyList<int> All = new[] { 20001, 20002, 20003, 20004, 20005 };

    /// <summary>A material list with each id once per scrap, as one cost per item, in the order they first appear.</summary>
    public static IReadOnlyList<Cost> Costs(IEnumerable<int> materials) => materials.GroupBy(id => id).Select(group => new Cost(group.Key, group.Count())).ToList();

    public static bool CanPay(IReadOnlyList<Cost> costs, Func<int, int> owned) => costs.All(cost => owned(cost.Item) >= cost.Count);

    /// <summary>The materials the screen counts along the top: the five scraps, then anything else a piece costs.</summary>
    public static IReadOnlyList<int> Shown(IEnumerable<IReadOnlyList<Cost>> costs) => All.Concat(costs.SelectMany(cost => cost).Select(cost => cost.Item)).Distinct().ToList();
}
