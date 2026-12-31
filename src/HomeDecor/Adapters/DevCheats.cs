using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using GameCore.HotUpdate;
using HomeDecor.Core;
using ExiledToolkit.Game;

namespace HomeDecor.Adapters;

/// <summary>
/// Test buttons for Cheat Menu's Mod tests tab. Cheat Menu finds this class by its name, so neither mod needs the other.
/// Each method is one button: its DisplayName is the label and its Description the help, as "English\nChinese". What
/// it returns is shown in Cheat Menu's log.
/// </summary>
public static class DevCheats
{
    private const string NotInGame = "load a save first";

    [DisplayName("Show pieces\n查看家居装饰家具")]
    [Description("Shows each piece the mod adds as the game has it now: storage, price and what it costs to place.\n显示游戏当前记录的每件家具：储物格、价格，以及摆放所需的材料。")]
    public static string ShowPieces()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = config?._Config_Furniture_Dict;
        var bags = config?._Config_Bag_Dict;

        if (furniture == null || bags == null) return NotInGame;

        var lines = new List<string>();

        foreach (var kind in PieceRows.Crafted.Concat(PieceRows.BuiltIns))
        {
            var ids = kind.Ids;

            if (!furniture.ContainsKey(ids.Furniture))
            {
                lines.Add($"{kind.Name} ({kind.Part}): not in the game's tables yet (furniture {ids.Furniture})");

                continue;
            }

            var row = furniture[ids.Furniture];
            var storage = kind.HasBag && bags.ContainsKey(row.BagId) && bags[row.BagId].Size is { Count: 2 } size ? $", storage {size[0]} x {size[1]}" : "";
            var cost = kind.IsCrafted ? $", costs {CurrentSettings.Of(kind).Materials}" : "";

            lines.Add($"{kind.Name} ({kind.Part}): furniture {ids.Furniture}{storage}, price {row.FurniturePrice}{cost}");
        }

        lines.Add($"Decorations: {PieceRows.Decorations.Count(kind => furniture.ContainsKey(kind.Ids.Furniture))} of {PieceRows.Decorations.Count} in the game's tables, at {CurrentSettings.DecorationCostPercent}% of their cost");

        return string.Join("\n", lines);
    }

    [DisplayName("Show built-in cabinets\n查看家里原有的吊柜")]
    [Description("Shows each cabinet that hangs in a home from the start: whether it stands, is packed or was taken down, and whether the old one on the wall is hidden.\n显示家里原有的每个吊柜：是摆着、打包了还是拆掉了，以及墙上原来那个有没有隐藏。")]
    public static string ShowBuiltIns()
    {
        var agents = GameHome.Agents;

        if (agents == null) return NotInGame;

        var lines = new List<string> { $"Swap {(CurrentSettings.IsSwapOn ? "on" : "off")}" };

        foreach (var kind in PieceRows.BuiltIns)
        {
            var state = GameHome.StateOf(agents, kind);
            var standing = GameHome.Standing(agents, kind);
            var where = standing.Count > 0 && GameHome.PositionOf(standing[0]) is { } at
                ? $" at ({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00}){(Placement.IsAtItsSpot(kind, at) ? ", its own spot" : ", moved")}"
                : "";

            lines.Add($"{kind.Part}: {state}{where}, old cabinet {(SceneryHider.IsHidden(kind) ? "hidden" : "showing")}");
        }

        return string.Join("\n", lines);
    }

    [DisplayName("Give scraps\n获得废料")]
    [Description("Puts 50 of each of the five scraps in your bag, for the decoration screen. What doesn't fit drops at your feet.\n往背包里放五种废料各 50 个，用来摆放装饰。放不下的会掉在脚边。")]
    public static string GiveScraps()
    {
        if (!HomeStock.IsReady) return NotInGame;

        HomeStock.Give(Scraps.All.Select(id => new Cost(id, 50)).ToList());

        return "gave 50 of each scrap";
    }
}
