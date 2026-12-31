using System;
using System.Linq;
using System.Reflection;

namespace HomeDecor.Adapters;

/// <summary>
/// Floor Plan, which this mod needs to load. It puts a decoration anywhere. When it can't take one, like when its
/// PlaceAnywhere setting is off, the decoration goes on the game's furniture spots. Its API is found by name the first
/// time it is needed, so this mod builds without its DLL, and every call fails soft.
/// </summary>
internal static class FloorPlanLink
{
    private const string ApiType = "FloorPlan.Api.FloorPlanApi";

    private static Func<int, Func<string, bool>, Action, bool>? _begin;
    private static Action? _cancel;
    private static bool _isLooked;

    /// <summary>Puts the piece in the player's hand. False when Floor Plan can't place it now, and then neither callback is called.</summary>
    public static bool Begin(int furniture, Func<string, bool> place, Action ended, Action<string> log)
    {
        if (!Find(log) || _begin == null) return false;

        try
        {
            return _begin(furniture, place, ended);
        }
        catch (Exception ex)
        {
            log("Floor Plan could not take the piece: " + ex);

            return false;
        }
    }

    public static void Cancel(Action<string> log)
    {
        try
        {
            _cancel?.Invoke();
        }
        catch (Exception ex)
        {
            log("Floor Plan could not let go of the piece: " + ex);
        }
    }

    private static bool Find(Action<string> log)
    {
        if (_isLooked) return _begin != null;

        _isLooked = true;

        try
        {
            var api = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "FloorPlan")?.GetType(ApiType);
            var begin = api?.GetMethod("Begin", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(int), typeof(Func<string, bool>), typeof(Action) }, null);
            var cancel = api?.GetMethod("Cancel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);

            if (begin == null || cancel == null)
            {
                log("Floor Plan has no way to take a decoration, so decorations go on the game's furniture spots");

                return false;
            }

            _cancel = (Action)Delegate.CreateDelegate(typeof(Action), cancel);
            _begin = (Func<int, Func<string, bool>, Action, bool>)Delegate.CreateDelegate(typeof(Func<int, Func<string, bool>, Action, bool>), begin);
            log("found Floor Plan: decorations can go anywhere");

            return true;
        }
        catch (Exception ex)
        {
            _begin = null;
            log("Floor Plan is installed but could not be reached: " + ex.Message);

            return false;
        }
    }
}
