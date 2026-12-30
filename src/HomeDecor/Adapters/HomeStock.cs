using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HomeDecor.Core;
using Il2CppCosts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;

namespace HomeDecor.Adapters;

/// <summary>Counts, takes and gives the player's materials, the way the workbench does: the bag and the storage it can reach.</summary>
internal static class HomeStock
{
    private const int HoursPerDay = 24;

    public static bool IsReady => Role != null && GameSingleton.Existing<BattleLogicWorld>()?._ItemManager != null;

    private static LeadingRole? Role => GameHome.Agents?.GetLeadingRole();

    /// <summary>How many of the item the player can spend. 0 when no save is loaded.</summary>
    public static int Owned(int item)
    {
        var items = GameSingleton.Existing<BattleLogicWorld>()?._ItemManager;
        var role = Role;

        return items == null || role == null ? 0 : items.GetCostableItemCount(role.InstanceId, item);
    }

    /// <summary>Takes the materials. False, and nothing is taken, when any of them is short: the game would take what there is.</summary>
    public static bool Pay(IReadOnlyList<Cost> costs)
    {
        var items = GameSingleton.Existing<BattleLogicWorld>()?._ItemManager;
        var role = Role;

        if (items == null || role == null || !Scraps.CanPay(costs, Owned)) return false;

        var taken = new Il2CppCosts();

        foreach (var cost in costs) taken[cost.Item] = cost.Count;

        items.BatchCostItems(role.InstanceId, taken, false);

        return true;
    }

    /// <summary>Puts the materials in the bag, and what doesn't fit on the ground.</summary>
    public static void Give(IReadOnlyList<Cost> costs)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var role = Role;

        if (world?._ItemManager is not { } items || config == null || role == null) return;

        var hour = world._GameTimeManager?.GetHour() ?? 0;

        foreach (var cost in costs)
        {
            var life = config.Get_Config_Item(cost.Item)?.Life ?? 0;
            var timeLeft = life <= 0 ? -1 : HoursPerDay * life;
            var given = 0;

            // One at a time, so the ones that fit are kept when the bag fills up on the way.
            while (given < cost.Count && items.TryAddItemToBag(role.InstanceId, cost.Item, 1, hour, timeLeft)) given++;

            if (given < cost.Count) world._DropItemManager?.DropItem(cost.Item, cost.Count - given, hour, timeLeft);
        }
    }
}
