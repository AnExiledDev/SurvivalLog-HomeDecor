using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HomeDecor.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;
using ExiledToolkit.Game;

namespace HomeDecor.Adapters;

/// <summary>
/// Saves each piece as its stock twin and turns it back on load (see <see cref="SaveTwin"/>). The furniture and
/// packed furniture saves are hooked after they write their ids. The load is hooked where the game gathers a chapter's
/// saves before it creates them. Moving furniture between chapters clones a save without its name, so the clone gets
/// the marker back. AgentManager.SaveGame keeps the chapter's list from the last load when no agent is alive at all,
/// and that list holds the pieces as loaded, so they are turned into stock pieces there. Every target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "pieces may not save as stock pieces";

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SavePlaced), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SavePacked), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsOurs), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
    }

    /// <summary>A standing piece also writes how much of its grid its things take up.</summary>
    private static void SavePlaced(Furniture __instance, AgentSave __0)
    {
        try
        {
            if (__0 == null || PieceRows.OfFurniture(__0.AgentConfigId) == null) return;

            var held = BagLimits.Needed(GameHome.Held(__instance));

            SaveAsStock(__0, held);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a piece as a stock piece", ex);
        }
    }

    private static void SavePacked(AgentSave __0)
    {
        try
        {
            if (__0 != null) SaveAsStock(__0, (0, 0));
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a piece as a stock piece", ex);
        }
    }

    /// <summary>Every packed thing and, on some saves, every thing in the chapter comes through here, so the rest is skipped first.</summary>
    private static void SaveAsStock(AgentSave save, (int Width, int Height) held)
    {
        if (!PieceRows.HasPiece(save.AgentConfigId, save.IsBagFurniture, save.BagFurnitureConfigId)) return;

        var fields = Read(save);

        fields.HeldWidth = held.Width;
        fields.HeldHeight = held.Height;

        if (SaveTwin.ToStock(ref fields, PieceRows.All)) Write(save, fields);
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already a stock piece, so nothing changes. When SaveGame kept
    /// the list from the last load instead, its pieces become stock pieces here. Their things are not loaded, so no size is
    /// written.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save, (0, 0));
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a piece as a stock piece", ex);
        }
    }

    /// <summary>
    /// Reads how much room each saved piece's things need, writes the rows with grids that big, then turns the marked
    /// stock pieces back into ours. A piece whose rows could not be written stays a stock piece, with its marker kept.
    /// The rows go in here because a new game's first start and every load pass through this before any furniture is
    /// created.
    /// </summary>
    private static void LoadAsOurs(Il2CppAgentSaves __0)
    {
        try
        {
            if (__0 == null) return;

            HeldSizes.Clear();

            for (var i = 0; i < __0.Count; i++)
            {
                if (__0[i] is not { } save) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, PieceRows.All) && fields.HeldWidth > 0)
                    HeldSizes.Add(PieceRows.OfFurniture(fields.AgentConfigId)?.Ids.Furniture ?? 0, fields.HeldWidth, fields.HeldHeight);
            }

            PieceTables.Current?.WriteNow();

            var kinds = SaveTwin.Loadable(PieceRows.All, PieceTables.Skipped);

            for (var i = 0; i < __0.Count; i++)
            {
                if (__0[i] is not { } save) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, kinds)) Write(save, fields);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a saved piece back as ours", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a piece through a chapter move", ex);
        }
    }

    internal static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        Name = save.Name,
        DyeSlot = save.FurnitureDyeSlot,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.Name = fields.Name;
    }
}
