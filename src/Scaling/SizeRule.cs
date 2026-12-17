using System;
using System.Text.RegularExpressions;
using FontScalerMod.Settings;

namespace FontScalerMod.Scaling;

/// <summary>Kinds of text a player can size independently.</summary>
internal enum TextGroup
{
    General,
    Card,

    /// <summary>The developer console and the version text in the corner, which are left alone.</summary>
    Excluded
}

/// <summary>What matters about the spot where a text stands.</summary>
/// <param name="Room">The largest size that does not run into what stands next to the text.</param>
internal readonly record struct TextPlace(TextGroup Group, int Room = TextPlace.Unlimited)
{
    public const int Unlimited = int.MaxValue;
}

/// <summary>The arithmetic of scaling. No engine types and no state.</summary>
internal static class SizeRule
{
    /// <summary>
    /// Text is easy to read at this size. Titles and banners are often larger without the mod and
    /// have no room to grow, so a percentage does not enlarge anything beyond it.
    /// </summary>
    private const int LargestUsefulSize = 48;

    private static readonly Regex InlineSize = new(@"\[font_size=(\d{1,4})\]", RegexOptions.CultureInvariant);

    /// <summary>The size to show a text at. Never smaller than without the mod.</summary>
    public static int Scale(int rawSize, FontSettings settings, TextPlace place)
    {
        int largest = FixedSize(settings, place) == null ? Math.Min(place.Room, LargestUsefulSize) : place.Room;
        return Math.Min(Enlarge(rawSize, settings, place), Math.Max(rawSize, largest));
    }

    /// <summary>The size the player asked for, whether there is room for it or not.</summary>
    private static int Enlarge(int rawSize, FontSettings settings, TextPlace place)
    {
        if (rawSize <= 0 || place.Group == TextGroup.Excluded)
        {
            return rawSize;
        }

        double scale = place.Group == TextGroup.Card ? settings.CardFontScale ?? settings.FontScale : settings.FontScale;
        double size = FixedSize(settings, place) ?? rawSize * scale;
        return Math.Max(rawSize, (int)Math.Round(size, MidpointRounding.AwayFromZero));
    }

    /// <summary>The fixed size, if it applies here. A size chosen for cards goes before it.</summary>
    private static double? FixedSize(FontSettings settings, TextPlace place) =>
        settings.Mode == FontScalingMode.Absolute && !(place.Group == TextGroup.Card && settings.CardFontScale != null)
            ? settings.AbsoluteFontSize
            : null;

    /// <summary>
    /// Limits for text that the game fits into a box. Only the upper limit grows: text gets as
    /// large as its box allows, and long text may still shrink as far as it does without the mod.
    /// Where the box grows with the text there is nothing to fit into. Without the mod the game
    /// settles one below the lower limit there, so that is the size to scale.
    /// </summary>
    public static (int Min, int Max) FitLimits(int rawMin, int rawMax, bool boxGrowsWithText, FontSettings settings, TextPlace place)
    {
        if (boxGrowsWithText)
        {
            return Exactly(Enlarge(Math.Max(1, rawMin - 1), settings, place));
        }

        return (rawMin, Scale(rawMax, settings, place));
    }

    /// <summary>
    /// Limits that give one size, whatever the box. With a lower limit above the upper one the game
    /// has nothing to search. Two equal limits would not do: if even that size does not fit, the
    /// game goes one below, and Godot draws size 0 at its default size. The box then grows, the
    /// next search runs, and so on until the stack overflows.
    /// </summary>
    public static (int Min, int Max) Exactly(int size) => (size + 1, size);

    /// <summary>Scales sizes written into the text itself, which theme overrides cannot reach.</summary>
    public static string ScaleInlineSizes(string text, FontSettings settings, TextPlace place) =>
        InlineSize.Replace(text, match => $"[font_size={Scale(int.Parse(match.Groups[1].ValueSpan), settings, place)}]");

    public static bool HasInlineSizes(string? text) =>
        text != null && text.Contains("[font_size=", StringComparison.Ordinal);
}
