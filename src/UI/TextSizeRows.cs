using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FontScalerMod.Settings;
using MegaCrit.Sts2.Core.Localization;

namespace FontScalerMod.UI;

/// <summary>One step of a settings row: the text it shows and the settings it stands for.</summary>
internal sealed record Choice(string Text, FontSettings Settings);

/// <summary>What a settings row is called and what it offers while the given settings are active.</summary>
internal sealed record SettingsRow(string Name, Func<FontSettings, IEnumerable<Choice>> Choices)
{
    public LocString Title => Localized($"{Name}.title");

    public LocString Description => Localized($"{Name}.description");

    public static LocString Localized(string key) => new("settings_ui", "FONTSCALERMOD-" + key);
}

/// <summary>The rows this mod adds to the game's settings screen.</summary>
internal static class TextSizeRows
{
    public static readonly SettingsRow[] All =
    [
        new("MODE", Modes),
        new("SIZE", Sizes),
        new("CARD_SIZE", CardSizes)
    ];

    private static IEnumerable<Choice> Modes(FontSettings current) =>
    [
        new(Text("MODE.percentage"), current with { Mode = FontScalingMode.Percentage }),
        new(Text("MODE.fixed"), current with { Mode = FontScalingMode.Absolute })
    ];

    private static IEnumerable<Choice> Sizes(FontSettings current) =>
        current.Mode == FontScalingMode.Absolute
            ? Steps(FontSettings.MinFixedSize, FontSettings.MaxFixedSize, 2.0, "0'px'", current.AbsoluteFontSize,
                size => current with { AbsoluteFontSize = size })
            : Percentages(current.FontScale, scale => current with { FontScale = scale });

    private static IEnumerable<Choice> CardSizes(FontSettings current) =>
        Percentages(current.CardFontScale, scale => current with { CardFontScale = scale })
            .Prepend(new Choice(Text("CARD_SIZE.same"), current with { CardFontScale = null }));

    private static IEnumerable<Choice> Percentages(double? current, Func<double, FontSettings> select) =>
        Steps(FontSettings.MinScale, FontSettings.MaxScale, 0.1, "0%", current, select);

    /// <summary>
    /// Lists the regular steps. A current value between two of them, for example 215% from an older
    /// version, becomes a step of its own, so that it is kept until the player changes it.
    /// </summary>
    private static IEnumerable<Choice> Steps(
        double min, double max, double step, string format, double? current, Func<double, FontSettings> select)
    {
        int count = (int)Math.Round((max - min) / step) + 1;
        List<double> values = Enumerable.Range(0, count).Select(i => Math.Round(min + i * step, 2)).ToList();
        if (current is { } value)
        {
            values.RemoveAll(regular => Format(regular) == Format(value));
            values.Add(value);
        }

        return values.Order().Select(v => new Choice(Format(v), select(v)));

        string Format(double v) => v.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string Text(string key) => SettingsRow.Localized(key).GetFormattedText();
}
