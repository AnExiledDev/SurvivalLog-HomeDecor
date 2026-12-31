using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using HomeDecor.Core;

namespace HomeDecor.Adapters;

/// <summary>
/// Puts a decoration on a furniture spot at once and takes one down again. It asks the same questions, in the same
/// order, as the game does for a package (InstallPlanManager.OnSelectBuildingPos), and then does what the end of the
/// game's install action does.
/// </summary>
internal static class SpotPlacer
{
    private const int NotInstalled = -1;
    private const string PlaceSound = "event:/UI/put_suliao";

    /// <summary>Whether the game is already placing or moving a piece of its own, so the next click belongs to it.</summary>
    public static bool IsGamePlacing()
    {
        var plans = GameSingleton.Existing<BattleLogicWorld>()?._InstallPlanManager;

        return plans != null && (plans._PendingBagFurnitureId_k__BackingField > 0 || plans._PendingMoveFurnitureId_k__BackingField > 0);
    }

    /// <summary>Whether the spot is still for sale, so a click on it opens the game's window for buying it.</summary>
    public static bool IsForSale(string spot)
    {
        var tags = GameSingleton.Existing<BattleLogicWorld>()?._TagManager;
        var config = GameSingleton.Existing<ConfigManager>();

        return tags != null && config != null && config.GetFurnitureSlotLockState(spot, new Func<string, bool>(tag => tags.HasTag(tag))) == FurnitureSlotLockState.Buyable;
    }

    /// <summary>Why the piece can't go on the spot, in the game's language, or null when it can.</summary>
    public static string? Refusal(PieceKind kind, string spot)
    {
        var isChinese = GameLanguage.IsChinese();
        var cannot = Texts.Screen.CannotPlace.Say(isChinese, kind.Title.Pick(isChinese));
        var furniture = kind.Ids.Furniture;

        if (GameSingleton.Existing<BattleLogicWorld>()?._InstallPlanManager is not { } plans || GameSingleton.Existing<ConfigManager>() is not { } config) return cannot;
        if (plans.IsTowerSlotLockedByWave(spot)) return cannot;
        if (plans.TryGetSubSlotTargetBlockTip(spot, out var blocked)) return blocked;
        if (!AreaUnlockConstants.IsSlotUnlocked(spot) || FloorTagConstants.IsSlotBlockedByPreDisasterFloor(spot) || IsForSale(spot)) return cannot;
        if (plans.IsInstallInProgress()) return GameKey.Text_InstallPlanManager_8;
        if (config.GetMapSlotTypeByName(spot) != kind.SlotType || !config.IsFurnitureAllowedOnSlot(furniture, spot)) return GameKey.Text_InstallPlanManager_1;

        plans.SweepStaleInstallTargets();
        plans.SweepStaleMoveTargets();

        if (plans.FindCellOccupant(spot) != null || plans.IsCellReservedByPending(spot, NotInstalled)) return GameKey.Text_InstallPlanManager_0;
        if (!config.IsFurnitureRoomAllowed(furniture, spot)) return GameKey.Text_Power_RoomNotAllowed;

        return plans.TryGetInstallLimitTip(furniture, out var limit) ? limit : null;
    }

    /// <summary>Puts the piece on the spot. False when the game could not make it.</summary>
    public static bool Put(PieceKind kind, int dye, string spot)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();

        if (world?._InstallPlanManager is not { } plans || world._AgentManager is not { } agents || config == null) return false;

        var floor = config.GetMapSlotFloorByName(spot);

        if (floor <= 0) return false;

        var pose = plans.GetPlacementPose(spot, kind.Ids.Furniture);
        var furniture = agents.CreateFurniture(kind.Ids.Furniture, 0, 0, floor, -1, pose.Item1, pose.Item2);

        if (furniture == null) return false;

        if (dye > 0) furniture.SetDyeSlot(dye);

        AgentTools.GetAgentComponent<SlotComponent>(furniture)?.Initialize(PosType.Building, spot, pose.Item1);
        furniture.AddInitBuff(null);

        if (kind.IsLamp) world.__PowerManager_k__BackingField?.RefreshBudgetAndPanel();

        if (kind.IsCrafted) world.__CodexManager_k__BackingField?.TryUnlock(CodexCategory.Furniture, kind.Ids.Furniture);
        plans.NotifyFurnitureOccupancy(furniture);
        EventDispatcherTools.NotifyGlobal<string, long, string>(EnumNotify_Fmod.Fmod_Play2dAction, PlaceSound, furniture.InstanceId, "");

        return true;
    }

    /// <summary>The decoration of ours that stands on the spot, or null.</summary>
    public static (PieceKind Kind, Furniture Furniture)? On(string spot)
    {
        if (GameSingleton.Existing<BattleLogicWorld>()?._InstallPlanManager?.FindCellOccupant(spot) is not { } furniture) return null;

        return PieceRows.OfFurniture(furniture.AgentConfigId) is { IsPlaceable: true } kind ? (kind, furniture) : null;
    }

    /// <summary>Takes the piece out of the home. False when the game kept it.</summary>
    public static bool TakeDown(PieceKind kind, Furniture furniture)
    {
        var id = furniture.InstanceId;

        AE_DisableFurniture.DemolishFurniture(furniture);

        if (GameHome.Agents?.GetAgent(id)?.TryCast<Furniture>() is { _IsShow_k__BackingField: true }) return false;

        if (kind.IsLamp) GameSingleton.Existing<BattleLogicWorld>()?.__PowerManager_k__BackingField?.RefreshBudgetAndPanel();

        return true;
    }

    /// <summary>Marks the spots the piece can go on, or puts every spot back with null.</summary>
    public static void MarkSpots(PieceKind? kind)
    {
        EventDispatcherTools.NotifyGlobal<int>(EnumNotify_Furniture.FilterBuildingPosRooms, kind?.Ids.Furniture ?? 0);
        EventDispatcherTools.NotifyGlobal<int>(EnumNotify_Furniture.FilterBuildingPosSlots, kind?.SlotType ?? 0);
    }

    /// <summary>Shows a line over the player, the way the game says a spot is taken.</summary>
    public static void Say(string text) => Ac_PopText_AddPopText.SendAction(text);
}
