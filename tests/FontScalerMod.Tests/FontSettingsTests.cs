using System.Collections.Generic;
using System.Text.Json;
using FontScalerMod.Settings;
using Xunit;

namespace FontScalerMod.Tests;

public class FontSettingsTests
{
    // ---- Files written by version 1 ----

    [Fact]
    public void Version1File_KeepsThePlayersChoices()
    {
        FontSettings settings = FontSettings.FromJson("""
            {
              "Mode": "Absolute",
              "FontScale": "2.15",
              "AbsoluteFontSize": "44"
            }
            """);

        Assert.Equal(FontScalingMode.Absolute, settings.Mode);
        Assert.Equal(2.15, settings.FontScale);
        Assert.Equal(44, settings.AbsoluteFontSize);
        Assert.Null(settings.CardFontScale);
    }

    [Fact]
    public void Version1CanReadTheFileBack()
    {
        // Version 1 reads a flat object of strings and nothing else.
        string json = new FontSettings { Mode = FontScalingMode.Absolute, FontScale = 2.15, AbsoluteFontSize = 44 }.ToJson();

        Dictionary<string, string> values = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;

        Assert.Equal("Absolute", values["Mode"]);
        Assert.Equal("2.15", values["FontScale"]);
        Assert.Equal("44", values["AbsoluteFontSize"]);
    }

    // ---- Incomplete and wrong values ----

    [Fact]
    public void MissingValues_UseDefaults() => Assert.Equal(FontSettings.Default, FontSettings.FromJson("{}"));

    [Fact]
    public void UnknownValues_AreIgnored() =>
        Assert.Equal(
            new FontSettings { FontScale = 1.5 },
            FontSettings.FromJson("""{"FontScale":"1.5","Colour":"red","Nested":{"a":[1,2]}}"""));

    [Theory]
    [InlineData("\"Huge\"")]
    [InlineData("\"7\"")]
    [InlineData("\"\"")]
    [InlineData("null")]
    [InlineData("[]")]
    public void UnusableMode_UsesTheDefault(string value) =>
        Assert.Equal(FontSettings.Default.Mode, FontSettings.FromJson($$"""{"Mode":{{value}}}""").Mode);

    [Theory]
    [InlineData("\"big\"")]
    [InlineData("\"2,15\"")]
    [InlineData("\"\"")]
    [InlineData("\"NaN\"")]
    [InlineData("\"Infinity\"")]
    [InlineData("\"-Infinity\"")]
    [InlineData("\"1e999\"")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("{}")]
    public void UnusableNumber_UsesTheDefault(string value)
    {
        FontSettings settings = FontSettings.FromJson(
            $$"""{"FontScale":{{value}},"AbsoluteFontSize":{{value}},"CardFontScale":{{value}}}""");

        Assert.Equal(FontSettings.Default, settings);
    }

    [Fact]
    public void OneUnusableValue_DoesNotCostTheOthers()
    {
        FontSettings settings = FontSettings.FromJson("""{"Mode":"Absolute","FontScale":"big","AbsoluteFontSize":"30"}""");

        Assert.Equal(FontScalingMode.Absolute, settings.Mode);
        Assert.Equal(FontSettings.Default.FontScale, settings.FontScale);
        Assert.Equal(30, settings.AbsoluteFontSize);
    }

    [Fact]
    public void HandEditedFile_MayUsePlainNumbersAndLowerCaseModes()
    {
        FontSettings settings = FontSettings.FromJson("""{"Mode":"absolute","FontScale":1.5,"AbsoluteFontSize":30}""");

        Assert.Equal(FontScalingMode.Absolute, settings.Mode);
        Assert.Equal(1.5, settings.FontScale);
        Assert.Equal(30, settings.AbsoluteFontSize);
    }

    // ---- Range ----

    [Theory]
    [InlineData("-4", FontSettings.MinScale)]
    [InlineData("0.2", FontSettings.MinScale)]
    [InlineData("99", FontSettings.MaxScale)]
    public void ScalesOutsideTheRange_AreLimited(string value, double expected)
    {
        FontSettings settings = FontSettings.FromJson($$"""{"FontScale":"{{value}}","CardFontScale":"{{value}}"}""");

        Assert.Equal(expected, settings.FontScale);
        Assert.Equal(expected, settings.CardFontScale);
    }

    [Theory]
    [InlineData("0", FontSettings.MinFixedSize)]
    [InlineData("500", FontSettings.MaxFixedSize)]
    public void FixedSizeOutsideTheRange_IsLimited(string value, double expected) =>
        Assert.Equal(expected, FontSettings.FromJson($$"""{"AbsoluteFontSize":"{{value}}"}""").AbsoluteFontSize);

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ValuesThatAreNotNumbers_NeverGetIn(double value)
    {
        FontSettings settings = new() { FontScale = value, AbsoluteFontSize = value, CardFontScale = value };

        Assert.Equal(FontSettings.Default, settings);
    }

    // ---- Cards ----

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"CardFontScale":""}""")]
    [InlineData("""{"CardFontScale":null}""")]
    public void WithoutACardScale_CardsFollowTheOtherText(string json) =>
        Assert.Null(FontSettings.FromJson(json).CardFontScale);

    // ---- Saving ----

    public static TheoryData<FontSettings> Choices => new()
    {
        FontSettings.Default,
        new FontSettings { FontScale = 1.15 },
        new FontSettings { FontScale = 2.15, CardFontScale = 1.0 },
        new FontSettings { Mode = FontScalingMode.Absolute, AbsoluteFontSize = 44, CardFontScale = 2.35 },
        new FontSettings { Mode = FontScalingMode.Absolute, AbsoluteFontSize = 60, FontScale = 3 }
    };

    [Theory]
    [MemberData(nameof(Choices))]
    public void SavedSettings_LoadUnchanged(FontSettings settings) =>
        Assert.Equal(settings, FontSettings.FromJson(settings.ToJson()));

    // German writes 2,15 and Arabic has its own decimal separator. Turkish is the usual trap for letter case.
    [Theory]
    [InlineData("de-DE")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    public void TheSystemLanguage_DoesNotMatter(string culture)
    {
        FontSettings settings = new() { Mode = FontScalingMode.Absolute, FontScale = 2.15, AbsoluteFontSize = 44, CardFontScale = 1.35 };
        string json = settings.ToJson();
        string description = settings.Describe();

        using InCulture _ = new(culture);

        Assert.Equal(settings, FontSettings.FromJson(json));
        Assert.Equal(json, settings.ToJson());
        Assert.Equal(description, settings.Describe());
    }

    // ---- Damaged files ----

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{")]
    [InlineData("""{"Mode":"Absolute",""")]
    [InlineData("""{"FontScale":}""")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("""["Absolute"]""")]
    public void DamagedFile_IsReportedAsJsonError(string json) =>
        Assert.ThrowsAny<JsonException>(() => FontSettings.FromJson(json));
}
