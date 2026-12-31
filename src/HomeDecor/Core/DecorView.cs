using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ExiledToolkit.Web;

namespace HomeDecor.Core;

/// <summary>One look of a tile: a dye of the piece, or a version of a decoration, which is a piece of its own.</summary>
/// <param name="Furniture">The furniture id it places.</param>
/// <param name="Slot">The game's dye slot, or 0 for the piece as it is.</param>
/// <param name="Colour">The dye's colour, or null when the look is picked by name.</param>
/// <param name="Icon">Its picture.</param>
/// <param name="Costs">What placing it costs.</param>
public sealed record DecorLook(int Furniture, int Slot, string Name, DyeColour? Colour, string Icon, IReadOnlyList<Cost> Costs);

/// <summary>One tile on the decoration screen.</summary>
public sealed record DecorItem(string Name, string Description, DecorTab Tab, string On, bool UsesPower, IReadOnlyList<DecorLook> Looks)
{
    /// <summary>The tiles for these pieces, in their order. Versions of one decoration share a tile, where its first one is.</summary>
    /// <param name="materialsOf">What a piece costs, each id once per piece of material.</param>
    public static IReadOnlyList<DecorItem> Of(IEnumerable<PieceKind> kinds, Func<PieceKind, IReadOnlyList<int>> materialsOf, bool isChinese) =>
        kinds.GroupBy(kind => (kind.Mod, kind.IsDecoration, kind.Title.En)).Select(group => Tile(group.ToList(), materialsOf, isChinese)).ToList();

    private static DecorItem Tile(IReadOnlyList<PieceKind> kinds, Func<PieceKind, IReadOnlyList<int>> materialsOf, bool isChinese)
    {
        var first = kinds[0];

        return new DecorItem(first.Title.Pick(isChinese), first.Description.Pick(isChinese), first.Tab, first.GoesOnTop ? "Top" : first.Surface.ToString(), first.IsLamp,
            kinds.SelectMany(kind => LooksOf(kind, Scraps.Costs(materialsOf(kind)), isChinese)).ToList());
    }

    private static IEnumerable<DecorLook> LooksOf(PieceKind kind, IReadOnlyList<Cost> costs, bool isChinese)
    {
        var id = kind.Ids.Furniture;

        yield return new DecorLook(id, 0, (kind.Decoration?.Version ?? Texts.Screen.PlainLook).Pick(isChinese), null, kind.WebIcon, costs);

        if (!kind.CanDye) yield break;

        foreach (var dye in Dyes.All) yield return new DecorLook(id, dye.Slot, dye.Name.Pick(isChinese), dye.Colour, kind.WebIcon, costs);
    }
}

/// <summary>A material the pieces cost, and how many the home has.</summary>
public sealed record DecorMaterial(int Item, string Name, string Icon, int Owned);

/// <summary>
/// Everything the decoration screen can show. It is long, so it goes to the page only when it changes, and what
/// changes while the player decorates is in <see cref="DecorView"/>.
/// </summary>
public static class DecorList
{
    public static string ToScript(IReadOnlyList<DecorItem> items) => "[" + string.Join(",", items.Select(Script)) + "]";

    private static string Script(DecorItem item)
    {
        var looks = string.Join(",", item.Looks.Select(Script));

        return $"{{\"name\":{JsText.Literal(item.Name)},\"about\":{JsText.Literal(item.Description)},\"tab\":\"{item.Tab}\",\"on\":\"{item.On}\",\"power\":{(item.UsesPower ? "true" : "false")},\"looks\":[{looks}]}}";
    }

    private static string Script(DecorLook look)
    {
        var costs = string.Join(",", look.Costs.Select(cost => $"[{Number(cost.Item)},{Number(cost.Count)}]"));

        return $"{{\"id\":{Number(look.Furniture)},\"slot\":{Number(look.Slot)},\"name\":{JsText.Literal(look.Name)},\"color\":{JsText.Literal(look.Colour is { } colour ? Css(colour) : "")},\"icon\":{JsText.Literal(look.Icon)},\"cost\":[{costs}]}}";
    }

    private static string Css(DyeColour colour) => $"rgb({Channel(colour.R)},{Channel(colour.G)},{Channel(colour.B)})";

    private static string Channel(float share) => Number((int)MathF.Round(Math.Clamp(share, 0f, 1f) * 255));

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}

/// <summary>What the decoration screen shows right now, on top of the list.</summary>
/// <param name="Placing">The furniture id being placed, or 0.</param>
/// <param name="IconSize">How big the pictures are, in percent.</param>
public sealed record DecorView(bool IsOpen, int Placing, int IconSize, IReadOnlyList<DecorMaterial> Materials)
{
    public static DecorView Closed(int iconSize) => new(false, 0, iconSize, new List<DecorMaterial>());

    public string ToScript()
    {
        var script = new StringBuilder("{\"open\":").Append(IsOpen ? "true" : "false")
            .Append(",\"placing\":").Append(Number(Placing))
            .Append(",\"size\":").Append(Number(IconSize))
            .Append(",\"mats\":[");

        script.AppendJoin(',', Materials.Select(material => $"{{\"id\":{Number(material.Item)},\"name\":{JsText.Literal(material.Name)},\"icon\":{JsText.Literal(material.Icon)},\"n\":{Number(material.Owned)}}}"));

        return script.Append("]}").ToString();
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
