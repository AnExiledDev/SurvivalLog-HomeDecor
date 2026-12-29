using System;
using System.Collections.Generic;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using HomeDecor.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using ExiledToolkit.Game;

namespace HomeDecor.Adapters;

/// <summary>
/// Hides the scenery cabinet a built-in piece takes the place of, and shows it again when the piece is gone. It finds
/// the cabinet by model name and position, switches off only what it found that way, and shows again only what it
/// switched off itself. It looks through every loaded scene when a run starts, when a setting changes and after the
/// mod removes a built-in piece. When the game streams in a scene or a part of one, it looks through that part only.
/// Never on a timer. The three MapNodeSearch targets were checked in GameAssembly.dll: no relative jump or call in
/// their first 14 bytes.
/// </summary>
internal static class SceneryHider
{
    private const string IfMissed = "a built-in cabinet's old scenery may show next to it until the next load";

    private static readonly Dictionary<IntPtr, (GameObject Scenery, PieceKind Kind)> Hidden = new();
    private static volatile bool _isAsked;
    private static PatchKit? _hooks;

    internal static Action<string> Log = _ => { };

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SceneryHider), typeof(MapNodeSearch), "LoadSceneRoot", postfix: nameof(AfterNewPart), consequence: IfMissed);
        hooks.Patch(typeof(SceneryHider), typeof(MapNodeSearch), "AttachChunk", postfix: nameof(AfterNewPart), consequence: IfMissed);
        hooks.Patch(typeof(SceneryHider), typeof(MapNodeSearch), "AttachBuilding", postfix: nameof(AfterNewBuilding), consequence: IfMissed);
    }

    /// <summary>Asks for a look through every loaded scene on the next frame. Safe from any thread.</summary>
    public static void Ask() => _isAsked = true;

    /// <summary>Called every frame on the main thread. Returns at its first line unless a look was asked for.</summary>
    public static void Tick()
    {
        if (!_isAsked) return;

        _isAsked = false;
        Refresh();
    }

    /// <summary>Hides or shows each built-in piece's scenery in every loaded scene, by where the piece is now.</summary>
    public static void Refresh()
    {
        ShowWhatIsGone();
        HideIn(LoadedRoots());
    }

    /// <summary>Whether this hid the scenery of that piece, for the test buttons.</summary>
    public static bool IsHidden(PieceKind kind)
    {
        foreach (var (_, (_, hiddenKind)) in Hidden)
            if (ReferenceEquals(hiddenKind, kind)) return true;

        return false;
    }

    private static void AfterNewPart(GameObject __result) => Guarded(() => HideIn(new[] { __result }));

    /// <summary>The game adds each building it streams in to the end of its list.</summary>
    private static void AfterNewBuilding(MapNodeSearch __instance) => Guarded(() =>
    {
        var buildings = __instance._streamedBuildings;

        if (buildings != null && buildings.Count > 0) HideIn(new[] { buildings[buildings.Count - 1] });
    });

    private static void Guarded(Action hide)
    {
        try
        {
            hide();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("hiding the scenery cabinets in a part of the map that loaded", ex);
        }
    }

    /// <summary>Hides the scenery of every piece that needs the wall, under these objects.</summary>
    private static void HideIn(IEnumerable<GameObject?> roots)
    {
        var toHide = NeedTheWall();

        if (toHide.Count == 0) return;

        foreach (var root in roots)
        {
            if (root == null) continue;

            foreach (var (scenery, kind) in Find(root, toHide))
            {
                if (Hidden.ContainsKey(scenery.Pointer) || !scenery.activeSelf) continue;

                scenery.SetActive(false);
                Hidden[scenery.Pointer] = (scenery, kind);
                Log($"hid the scenery {scenery.name} where the {kind.Part} hangs");
            }
        }
    }

    /// <summary>Shows again what this hid, where the piece no longer needs the wall.</summary>
    private static void ShowWhatIsGone()
    {
        var toHide = NeedTheWall();
        var shown = new List<IntPtr>();

        foreach (var (pointer, (scenery, kind)) in Hidden)
        {
            if (scenery == null || scenery.WasCollected)
            {
                shown.Add(pointer);

                continue;
            }

            if (toHide.Contains(kind)) continue;

            scenery.SetActive(true);
            shown.Add(pointer);
            Log($"showed the scenery {scenery.name} again: the {kind.Part} is gone");
        }

        foreach (var pointer in shown) Hidden.Remove(pointer);
    }

    /// <summary>The built-in pieces whose scenery must stay hidden now. None when no run is loaded.</summary>
    private static List<PieceKind> NeedTheWall()
    {
        var agents = GameHome.Agents;
        var need = new List<PieceKind>();

        if (agents == null) return need;

        foreach (var kind in PieceRows.BuiltIns)
            if (SceneryHide.Hides(GameHome.StateOf(agents, kind), IsKnown(kind), CurrentSettings.IsSwapOn)) need.Add(kind);

        return need;
    }

    private static bool IsKnown(PieceKind kind)
    {
        foreach (var written in PieceTables.Written)
            if (ReferenceEquals(written, kind)) return true;

        return false;
    }

    private static List<GameObject?> LoadedRoots()
    {
        var roots = new List<GameObject?>();

        for (var s = 0; s < SceneManager.sceneCount; s++)
        {
            var scene = SceneManager.GetSceneAt(s);

            if (scene.isLoaded) roots.AddRange(scene.GetRootGameObjects());
        }

        return roots;
    }

    /// <summary>Every object under <paramref name="root"/> that is the scenery cabinet of one of these pieces.</summary>
    private static List<(GameObject Scenery, PieceKind Kind)> Find(GameObject root, List<PieceKind> kinds)
    {
        var found = new List<(GameObject, PieceKind)>();

        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            var name = transform.name;

            if (!name.StartsWith("P_", StringComparison.Ordinal)) continue;

            var at = transform.position;
            var pivot = new Point(at.x, at.y, at.z);

            foreach (var kind in kinds)
                if (kind.Scenery is { } spot && SceneryHide.IsTheCabinet(name, pivot, spot)) found.Add((transform.gameObject, kind));
        }

        return found;
    }
}
