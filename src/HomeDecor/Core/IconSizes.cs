namespace HomeDecor.Core;

/// <summary>How big the pictures on the decoration screen can be, in percent of their normal size.</summary>
public static class IconSizes
{
    public const int Smallest = 75;
    public const int Normal = 100;
    public const int Biggest = 200;

    public static bool IsAllowed(int percent) => percent is >= Smallest and <= Biggest;
}
