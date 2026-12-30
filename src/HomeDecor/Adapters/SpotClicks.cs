using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace HomeDecor.Adapters;

/// <summary>
/// Clicks on furniture spots in Planning Mode, before the game acts on them. The decoration screen takes the ones that
/// are for it, and the rest go on to the game.
/// </summary>
internal static class SpotClicks
{
    private static PatchKit? _hooks;

    /// <summary>Asked with the name of the clicked spot. True takes the click, so the game doesn't see it.</summary>
    public static Func<string, bool>? Takes { get; set; }

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(SpotClicks), typeof(InstallPlanManager), "OnSelectBuildingPos", prefix: nameof(BeforeSelect),
            done: "the decoration screen gets clicks on furniture spots", consequence: "decorations can't be placed on the game's spots or taken back");
    }

    private static bool BeforeSelect(string nodeName)
    {
        try
        {
            return string.IsNullOrEmpty(nodeName) || Takes?.Invoke(nodeName) != true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("handling a click on a furniture spot", ex);

            return true;
        }
    }
}
