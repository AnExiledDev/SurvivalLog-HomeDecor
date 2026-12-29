using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HomeDecor.Core;

namespace HomeDecor.Adapters;

/// <summary>Reads where the pieces are in the loaded save and what they hold. Every read returns nothing when no run is loaded.</summary>
internal static class GameHome
{
    public static AgentManager? Agents => GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;

    private static ItemManager? Items => GameSingleton.Existing<BattleLogicWorld>()?._ItemManager;

    /// <summary>Every piece of this kind that stands somewhere, moved or not.</summary>
    public static List<Furniture> Standing(AgentManager agents, PieceKind kind)
    {
        var standing = new List<Furniture>();
        var found = agents.GetFurnituresByConfigId(kind.Ids.Furniture);

        for (var i = 0; found != null && i < found.Count; i++)
            if (found[i] is { } furniture && !furniture.IsDead) standing.Add(furniture);

        return standing;
    }

    /// <summary>Whether a piece of this kind is packed up in a bag.</summary>
    public static bool IsPacked(AgentManager agents, PieceKind kind)
    {
        var packed = agents.GetAllBagFurnitures();

        for (var i = 0; packed != null && i < packed.Count; i++)
            if (packed[i] is { } bag && !bag.IsDead && bag._FurnitureConfigId_k__BackingField == kind.Ids.Furniture) return true;

        return false;
    }

    /// <summary>Whether the player took the built-in piece down. The game keeps the guidance row ids of those.</summary>
    public static bool IsTakenDown(AgentManager agents, PieceKind kind)
    {
        var role = agents.GetLeadingRole();
        var build = role == null ? null : AgentTools.GetAgentComponent<BuildComponent>(role);
        var record = build?.GetDemolishedGuidanceIds();

        return record != null && record.Contains(kind.Ids.Furniture);
    }

    public static PieceState StateOf(AgentManager agents, PieceKind kind) =>
        SceneryHide.StateOf(Standing(agents, kind).Count > 0, IsPacked(agents, kind), IsTakenDown(agents, kind));

    /// <summary>What the piece holds, each stack as where it sits in the grid. A pooled item can sit in a list it no longer belongs to.</summary>
    public static List<StoredItem> Held(Furniture furniture)
    {
        var held = new List<StoredItem>();
        var items = Items;
        var owner = furniture.InstanceId;
        var list = items?.GetItemDataList(owner);

        for (var i = 0; list != null && i < list.Count; i++)
        {
            if (list[i] is not { } item || item.OwnerId != owner || item.ItemCount <= 0) continue;

            var at = item.BagPos;
            var size = item.ItemSize;

            held.Add(new StoredItem(at.x, at.y, size.x, size.y));
        }

        return held;
    }

    public static bool IsEmpty(Furniture furniture) => Held(furniture).Count == 0;

    /// <summary>The part of the grid the things in every standing piece of this kind take up.</summary>
    public static (int Width, int Height) Needed(AgentManager agents, PieceKind kind)
    {
        var items = new List<StoredItem>();

        foreach (var furniture in Standing(agents, kind)) items.AddRange(Held(furniture));

        return BagLimits.Needed(items);
    }

    public static Point? PositionOf(Furniture furniture)
    {
        var at = AgentTools.GetAgentComponent<TransformComponent>(furniture);

        if (at == null) return null;

        var position = at.Position;

        return new Point(position.x, position.y, position.z);
    }
}
