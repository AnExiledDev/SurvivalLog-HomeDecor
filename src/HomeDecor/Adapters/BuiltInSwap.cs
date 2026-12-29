using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HomeDecor.Core;
using UnityEngine;

namespace HomeDecor.Adapters;

/// <summary>
/// Puts the built-in cabinets in the homes. Right before AgentManager.StartBattle, on a new game and on every load, it
/// writes the pieces' rows, adds a map point for each cabinet to the map the game just loaded, and writes one guidance
/// row per cabinet. The game then sets each one down by itself, unless the save already has it or the player took it
/// down. A cabinet whose rows or map point did not go in gets no guidance row, so its scenery stays. After the start,
/// the scenery is hidden where a real cabinet stands.
/// When the swap is turned off, the guidance rows go at the next start. Each empty cabinet that stands is removed right
/// away, and again after every load while the swap is off, so its scenery comes back. A cabinet that holds things
/// stays, and the log says to empty it.
/// StartBattle and RemoveFurniture were checked in GameAssembly.dll: no relative jump or call in their first 14 bytes.
/// </summary>
internal static class BuiltInSwap
{
    private const string IfMissed = "the cabinets on the home's walls stay scenery";

    private static volatile bool _isOffAsked;
    private static PatchKit? _hooks;

    internal static Action<string> Log = _ => { };

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(BuiltInSwap), typeof(AgentManager), "StartBattle", prefix: nameof(BeforeStart), postfix: nameof(AfterStart), consequence: IfMissed);
    }

    /// <summary>The swap setting changed. Safe from any thread: the work happens on the next frame.</summary>
    public static void Set(bool isOn)
    {
        CurrentSettings.SetSwap(isOn);

        if (!isOn) _isOffAsked = true;

        SceneryHider.Ask();
    }

    /// <summary>Called every frame on the main thread. Returns at its first line unless the swap was just turned off.</summary>
    public static void Tick()
    {
        if (!_isOffAsked) return;

        var agents = GameHome.Agents;

        if (agents == null) return;

        _isOffAsked = false;
        RemoveEmpty(agents);
        SceneryHider.Refresh();
    }

    private static void BeforeStart()
    {
        try
        {
            PieceTables.Current?.WriteNow();

            var config = GameSingleton.Existing<ConfigManager>();
            var tables = PieceTables.Current;

            if (config == null || tables == null) return;

            // Uninstall prep takes the empty cabinets out of the save, so the game must not set them down again.
            var canStand = CurrentSettings.IsSwapOn && !UninstallPrep.IsOn ? WithMapPoints(config) : new List<PieceKind>();

            tables.WriteGuidance(config, canStand);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("adding the built-in cabinets before the run starts", ex);
        }
    }

    private static void AfterStart()
    {
        try
        {
            // The game loads what the cabinets hold after this, in ItemManager.StartBattle, so an empty one is only
            // looked for on the next frame.
            if (!CurrentSettings.IsSwapOn) _isOffAsked = true;

            SceneryHider.Refresh();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("hiding the scenery cabinets after the run started", ex);
        }
    }

    /// <summary>
    /// Adds a map point for every built-in piece the tables know, and returns those whose point went in. The map holds
    /// only the home being played, and the game makes it afresh for each, so this runs on every start.
    /// </summary>
    private static List<PieceKind> WithMapPoints(ConfigManager config)
    {
        var placed = new List<PieceKind>();
        var map = config._customCache_k__BackingField?.MapConfig;
        var points = map?.NodeMap;
        var turns = map?.NodeRotationMap;

        if (points == null || turns == null)
        {
            Log("the map has no list of points yet, so the built-in cabinets are not added this time");

            return placed;
        }

        foreach (var kind in PieceTables.Written)
        {
            if (kind.Scenery is not { } spot) continue;

            var name = PieceRows.NodeName(kind);
            var at = Placement.NodePoint(kind);

            points[name] = new Vector3(at.X, at.Y, at.Z);
            turns[name] = Quaternion.Euler(0f, spot.Turn, 0f);
            placed.Add(kind);
        }

        return placed;
    }

    /// <summary>Removes each built-in cabinet that stands and holds nothing. Never one with things in it.</summary>
    private static void RemoveEmpty(AgentManager agents)
    {
        foreach (var kind in PieceRows.BuiltIns)
        {
            foreach (var furniture in GameHome.Standing(agents, kind))
            {
                if (GameHome.IsEmpty(furniture))
                {
                    agents.RemoveFurniture(furniture.InstanceId);
                    Log($"the built-in swap is off, so the empty {kind.Part} was taken off the wall and its scenery is back");
                }
                else
                {
                    Log($"the built-in swap is off, but the {kind.Part} still holds things. Empty it, then take it down or save and load again");
                }
            }
        }
    }
}
