using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ExiledToolkit.Web;

namespace HomeDecor.Core;

/// <summary>A colour a piece comes in. Slot 0 is its own look, with no colour to show.</summary>
public sealed record DecorLook(int Slot, string Name, DyeColour? Colour);

/// <summary>A piece on the decoration screen, with its text in the game's language.</summary>
public sealed record DecorItem(int Furniture, string Name, string Description, DecorTab Tab, Surface Surface, bool UsesPower, string Icon, IReadOnlyList<DecorLook> Looks, IReadOnlyList<Cost> Costs)
{
    public static DecorItem Of(PieceKind kind, IReadOnlyList<int> materials, bool isChinese)
    {
        var looks = new List<DecorLook> { new(0, Texts.Screen.PlainLook.Pick(isChinese), null) };

        if (kind.CanDye) looks.AddRange(Dyes.All.Select(dye => new DecorLook(dye.Slot, dye.Name.Pick(isChinese), dye.Colour)));

        return new DecorItem(kind.Ids.Furniture, kind.Title.Pick(isChinese), kind.Description.Pick(isChinese), kind.Tab, kind.Surface, kind.IsLamp, kind.WebIcon, looks, Scraps.Costs(materials));
    }
}

/// <summary>A material the screen counts, and how many the player has.</summary>
public sealed record DecorMaterial(int Item, string Name, string Icon, int Owned);

/// <summary>
/// What the page draws. While the screen is closed only its button shows, so nothing else is sent. Placing is the
/// furniture in the player's hand, or 0.
/// </summary>
public sealed record DecorView(bool IsOpen, int Placing, int IconSize, IReadOnlyList<DecorMaterial> Materials, IReadOnlyList<DecorItem> Items)
{
    public static DecorView Closed(int iconSize) => new(false, 0, iconSize, new List<DecorMaterial>(), new List<DecorItem>());

    /// <summary>The view as a JavaScript object. The same view always gives the same text.</summary>
    public string ToScript()
    {
        var script = new StringBuilder("{\"open\":").Append(IsOpen ? "true" : "false")
            .Append(",\"placing\":").Append(Number(Placing))
            .Append(",\"size\":").Append(Number(IconSize))
            .Append(",\"mats\":[");

        script.AppendJoin(',', Materials.Select(material => $"{{\"id\":{Number(material.Item)},\"name\":{JsText.Literal(material.Name)},\"icon\":{JsText.Literal(material.Icon)},\"n\":{Number(material.Owned)}}}"));
        script.Append("],\"items\":[");
        script.AppendJoin(',', Items.Select(Script));

        return script.Append("]}").ToString();
    }

    private static string Script(DecorItem item)
    {
        var looks = string.Join(",", item.Looks.Select(look => $"{{\"slot\":{Number(look.Slot)},\"name\":{JsText.Literal(look.Name)},\"color\":{JsText.Literal(look.Colour is { } colour ? Css(colour) : "")}}}"));
        var costs = string.Join(",", item.Costs.Select(cost => $"[{Number(cost.Item)},{Number(cost.Count)}]"));

        return $"{{\"id\":{Number(item.Furniture)},\"name\":{JsText.Literal(item.Name)},\"about\":{JsText.Literal(item.Description)},\"tab\":\"{item.Tab}\",\"on\":\"{item.Surface}\",\"power\":{(item.UsesPower ? "true" : "false")},\"icon\":{JsText.Literal(item.Icon)},\"looks\":[{looks}],\"cost\":[{costs}]}}";
    }

    private static string Css(DyeColour colour) => $"rgb({Channel(colour.R)},{Channel(colour.G)},{Channel(colour.B)})";

    private static string Channel(float share) => Number((int)System.MathF.Round(System.Math.Clamp(share, 0f, 1f) * 255));

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
