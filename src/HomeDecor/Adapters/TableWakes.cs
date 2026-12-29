using System.Threading;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;

namespace HomeDecor.Adapters;

/// <summary>
/// Wakes the table check when what it reads may have changed. ConfigManager.Initialize loads the tables and both
/// languages, then calls InitTowerWaveRewardTiers as its very last step. The list of dyeable furniture is built in
/// RebuildDyeableFurnitureIds. The English and Chinese text only loads once, but ConfigManager.BuildCommunityMergedMap
/// makes a new text table for a translation pack when the player picks one, and the pieces' names have to go into it
/// again. A setting change wakes the check too. The game asks Steam which DLC the player has once and keeps the
/// answer. It asks again in DlcUnlockManager.StartBattle, when a run starts, and in DlcEntitlement.OnDlcInstalled, when
/// Steam says a DLC was installed. Both wake the check, so the pieces that need a DLC are offered as soon as the game
/// knows. If a hook cannot go in, the check wakes every second instead, since then nothing tells it the tables changed.
/// All five targets were checked in GameAssembly.dll: no relative jump or call in their first 14 bytes.
/// Never hook the MoveNext of an async method here: those are structs, the hook runs the game's code on a copy, and
/// the game then loads its tables over and over.
/// </summary>
internal static class TableWakes
{
    private static int _count;

    /// <summary>How many wakes there have been. Goes up from any thread.</summary>
    public static int Count => Volatile.Read(ref _count);

    public static bool IsPolling { get; private set; }

    public static void Wake() => Interlocked.Increment(ref _count);

    public static void Apply(PatchKit hooks)
    {
        const string consequence = "the pieces' rows are checked every second instead";

        var isPlaced = hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "InitTowerWaveRewardTiers", postfix: nameof(AfterLoad), consequence: consequence);

        isPlaced &= hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "RebuildDyeableFurnitureIds", postfix: nameof(AfterLoad), consequence: consequence);

        isPlaced &= hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "BuildCommunityMergedMap", postfix: nameof(AfterLoad), consequence: consequence);

        isPlaced &= hooks.Patch(typeof(TableWakes), typeof(DlcUnlockManager), "StartBattle", postfix: nameof(AfterLoad), consequence: consequence);

        isPlaced &= hooks.Patch(typeof(TableWakes), typeof(DlcEntitlement), "OnDlcInstalled", postfix: nameof(AfterLoad), consequence: consequence);

        if (!isPlaced) IsPolling = true;
    }

    private static void AfterLoad() => Wake();
}
