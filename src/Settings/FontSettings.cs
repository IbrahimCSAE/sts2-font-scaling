using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace FontScalerMod.Settings;

public enum FontScalingMode
{
    /// <summary>Every text keeps its place in the hierarchy and is multiplied by a factor.</summary>
    Percentage,

    /// <summary>Text below one pixel size is brought up to it.</summary>
    Absolute
}

/// <summary>
/// The player's choices. Immutable, always within range, and free of Godot types so it can be
/// tested outside the game.
/// </summary>
public sealed record FontSettings
{
    public const double MinScale = 1.0;
    public const double MaxScale = 3.0;
    public const double MinFixedSize = 14.0;
    public const double MaxFixedSize = 60.0;

    public static readonly FontSettings Default = new();

    private readonly double _fontScale = 1.25;
    private readonly double _absoluteFontSize = 24.0;
    private readonly double? _cardFontScale;

    public FontScalingMode Mode { get; init; } = FontScalingMode.Percentage;

    public double FontScale
    {
        get => _fontScale;
        init => _fontScale = Clamp(value, MinScale, MaxScale, 1.25);
    }

    public double AbsoluteFontSize
    {
        get => _absoluteFontSize;
        init => _absoluteFontSize = Clamp(value, MinFixedSize, MaxFixedSize, 24.0);
    }

    /// <summary>Scale for text printed on cards, or null to treat cards like all other text.</summary>
    public double? CardFontScale
    {
        get => _cardFontScale;
        init => _cardFontScale = value is { } scale && double.IsFinite(scale)
            ? Math.Clamp(scale, MinScale, MaxScale)
            : null;
    }

    public string Describe()
    {
        string text = Mode == FontScalingMode.Absolute
            ? FormattableString.Invariant($"fixed {AbsoluteFontSize:0}px")
            : FormattableString.Invariant($"scale {FontScale:0.##}");
        return CardFontScale is { } card
            ? FormattableString.Invariant($"{text}, cards {card:0.##}")
            : text;
    }

    // The file format is the one BaseLib wrote for versions 1.x: a flat JSON object whose values
    // are all strings. Keeping it means existing players keep their settings.

    public string ToJson()
    {
        Dictionary<string, string> values = new()
        {
            [nameof(Mode)] = Mode.ToString(),
            [nameof(FontScale)] = FontScale.ToString(CultureInfo.InvariantCulture),
            [nameof(AbsoluteFontSize)] = AbsoluteFontSize.ToString(CultureInfo.InvariantCulture),
            [nameof(CardFontScale)] = CardFontScale?.ToString(CultureInfo.InvariantCulture) ?? ""
        };
        return JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Reads what it can and uses defaults for the rest.</summary>
    /// <exception cref="JsonException">The text is not a JSON object.</exception>
    public static FontSettings FromJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Expected a JSON object.");
        }

        return new FontSettings
        {
            Mode = Enum.TryParse(Read(root, nameof(Mode)), ignoreCase: true, out FontScalingMode mode)
                   && Enum.IsDefined(mode)
                ? mode
                : Default.Mode,
            FontScale = ReadNumber(root, nameof(FontScale)) ?? Default.FontScale,
            AbsoluteFontSize = ReadNumber(root, nameof(AbsoluteFontSize)) ?? Default.AbsoluteFontSize,
            CardFontScale = ReadNumber(root, nameof(CardFontScale))
        };
    }

    private static string? Read(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value) ? value.ToString() : null;

    private static double? ReadNumber(JsonElement root, string name) =>
        double.TryParse(Read(root, name), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
        && double.IsFinite(number)
            ? number
            : null;

    private static double Clamp(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
