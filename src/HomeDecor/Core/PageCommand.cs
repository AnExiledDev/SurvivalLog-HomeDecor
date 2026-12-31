using System;
using System.Globalization;

namespace HomeDecor.Core;

/// <summary>
/// What the decoration screen asks for. It sends "slmod|homedecor|" followed by a verb and its arguments; anything else
/// parses to Unknown so it can be logged rather than acted on.
/// </summary>
public abstract record PageCommand
{
    public const string Prefix = "slmod|homedecor|";

    private PageCommand()
    {
    }

    /// <summary>The page loaded the script and has nothing to show yet.</summary>
    public sealed record Ready : PageCommand;

    /// <summary>The web view reloaded and lost the script.</summary>
    public sealed record NoScript : PageCommand;

    /// <summary>The search box got or lost the keyboard.</summary>
    public sealed record Focus(bool IsTyping) : PageCommand;

    public sealed record Open : PageCommand;

    public sealed record Close : PageCommand;

    /// <summary>Start placing this furniture in the dye of this slot, 0 for none.</summary>
    public sealed record Place(int Furniture, int Slot) : PageCommand;

    /// <summary>Stop placing.</summary>
    public sealed record Stop : PageCommand;

    /// <summary>The slider was let go at this size.</summary>
    public sealed record IconSize(int Percent) : PageCommand;

    public sealed record Unknown(string Message) : PageCommand;

    public static PageCommand Parse(string message)
    {
        if (!message.StartsWith(Prefix, StringComparison.Ordinal)) return new Unknown(message);

        var parts = message.Substring(Prefix.Length).Split('|');

        return (parts[0], parts.Length) switch
        {
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("open", 1) => new Open(),
            ("close", 1) => new Close(),
            ("stop", 1) => new Stop(),
            ("focus", 2) when parts[1] is "0" or "1" => new Focus(parts[1] == "1"),
            ("place", 3) when TryNumber(parts[1], out var furniture) && TryNumber(parts[2], out var slot) && slot <= Dyes.All.Count => new Place(furniture, slot),
            ("icons", 2) when TryNumber(parts[1], out var percent) && IconSizes.IsAllowed(percent) => new IconSize(percent),
            _ => new Unknown(message),
        };
    }

    private static bool TryNumber(string text, out int number) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
