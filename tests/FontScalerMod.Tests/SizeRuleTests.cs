using System;
using FontScalerMod.Scaling;
using FontScalerMod.Settings;
using Xunit;

namespace FontScalerMod.Tests;

public class SizeRuleTests
{
    private static readonly FontSettings Normal = Percent(100);
    private static readonly TextPlace General = new(TextGroup.General);
    private static readonly TextPlace Card = new(TextGroup.Card);
    private static readonly TextPlace Excluded = new(TextGroup.Excluded);

    private static FontSettings Percent(int percent, int? cards = null) =>
        new() { FontScale = percent / 100.0, CardFontScale = cards / 100.0 };

    private static FontSettings Fixed(double pixels) =>
        new() { Mode = FontScalingMode.Absolute, AbsoluteFontSize = pixels };

    // ---- Percentage ----

    [Theory]
    [InlineData(20, 100, 20)]
    [InlineData(20, 125, 25)]
    [InlineData(22, 200, 44)]
    [InlineData(16, 300, 48)]
    [InlineData(1, 100, 1)]
    public void Percentage_MultipliesTheSize(int raw, int percent, int expected) =>
        Assert.Equal(expected, SizeRule.Scale(raw, Percent(percent), General));

    [Theory]
    [InlineData(10, 125, 13)] // 12.5
    [InlineData(22, 125, 28)] // 27.5
    [InlineData(21, 150, 32)] // 31.5
    [InlineData(21, 110, 23)] // 23.1
    public void Percentage_RoundsToTheNearestPixelAndHalvesUp(int raw, int percent, int expected) =>
        Assert.Equal(expected, SizeRule.Scale(raw, Percent(percent), General));

    [Fact]
    public void Percentage_KeepsLargerTextAtLeastAsLarge()
    {
        for (int percent = 100; percent <= 300; percent += 5)
        {
            for (int raw = 1; raw < 120; raw++)
            {
                Assert.True(
                    SizeRule.Scale(raw, Percent(percent), General)
                    <= SizeRule.Scale(raw + 1, Percent(percent), General),
                    $"{raw}px and {raw + 1}px change places at {percent}%");
            }
        }
    }

    [Theory]
    [InlineData(36, 200, 48)]
    [InlineData(48, 125, 48)]
    [InlineData(120, 300, 120)]
    public void Percentage_DoesNotEnlargeTextThatIsLargeAlready(int raw, int percent, int expected) =>
        Assert.Equal(expected, SizeRule.Scale(raw, Percent(percent), General));

    // ---- Fixed size ----

    [Theory]
    [InlineData(18, 44)]
    [InlineData(44, 44)]
    [InlineData(72, 72)]
    public void FixedMode_BringsSmallerTextUpToOneSize(int raw, int expected) =>
        Assert.Equal(expected, SizeRule.Scale(raw, Fixed(44), General));

    [Fact]
    public void FixedMode_RoundsToWholePixels() =>
        Assert.Equal(24, SizeRule.Scale(18, Fixed(23.5), General));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SizesThatMeanNoSize_AreLeftAlone(int raw)
    {
        Assert.Equal(raw, SizeRule.Scale(raw, Percent(200), General));
        Assert.Equal(raw, SizeRule.Scale(raw, Fixed(44), General));
    }

    // ---- Groups ----

    [Fact]
    public void CardScale_AppliesToCardsOnly()
    {
        FontSettings settings = Percent(200, cards: 150);

        Assert.Equal(30, SizeRule.Scale(20, settings, Card));
        Assert.Equal(40, SizeRule.Scale(20, settings, General));
    }

    [Fact]
    public void CardScale_AlsoReplacesAFixedSize()
    {
        FontSettings settings = Fixed(44) with { CardFontScale = 1.5 };

        Assert.Equal(30, SizeRule.Scale(20, settings, Card));
        Assert.Equal(44, SizeRule.Scale(20, settings, General));
    }

    [Fact]
    public void WithoutACardScale_CardsFollowTheOtherText()
    {
        Assert.Equal(40, SizeRule.Scale(20, Percent(200), Card));
        Assert.Equal(44, SizeRule.Scale(20, Fixed(44), Card));
    }

    // ---- Spots with little room ----

    [Fact]
    public void TightSpot_LimitsTheSizeInBothModes()
    {
        TextPlace tight = new(TextGroup.General, Room: 36);

        Assert.Equal(27, SizeRule.Scale(18, Percent(150), tight));
        Assert.Equal(36, SizeRule.Scale(18, Percent(300), tight));
        Assert.Equal(36, SizeRule.Scale(18, Fixed(44), tight));
        Assert.Equal((12, 36), SizeRule.FitLimits(12, 28, boxGrowsWithText: false, Percent(200), tight));
    }

    [Fact]
    public void TightSpot_NeverMakesTextSmallerThanNormal() =>
        Assert.Equal(40, SizeRule.Scale(40, Percent(200), new TextPlace(TextGroup.General, Room: 36)));

    [Fact]
    public void ExcludedText_NeverChanges()
    {
        foreach (FontSettings settings in new[] { Percent(300, cards: 300), Fixed(60) })
        {
            Assert.Equal(18, SizeRule.Scale(18, settings, Excluded));
            Assert.Equal((12, 21), SizeRule.FitLimits(12, 21, boxGrowsWithText: false, settings, Excluded));
            Assert.Equal(11, ShownWhereTheBoxGrows(12, 21, settings, Excluded));
            Assert.Equal("[font_size=18]x", SizeRule.ScaleInlineSizes("[font_size=18]x", settings, Excluded));
        }
    }

    // ---- Text fitted into a box ----

    [Fact]
    public void FittedText_MayGrowButStillShrinksAsFarAsBefore() =>
        Assert.Equal((12, 42), SizeRule.FitLimits(12, 21, boxGrowsWithText: false, Percent(200), General));

    [Fact]
    public void FittedText_AimsForTheFixedSize() =>
        Assert.Equal((12, 44), SizeRule.FitLimits(12, 21, boxGrowsWithText: false, Fixed(44), General));

    [Fact]
    public void FittedText_IgnoresASmallerFixedSize() =>
        Assert.Equal((32, 100), SizeRule.FitLimits(32, 100, boxGrowsWithText: false, Fixed(14), General));

    [Fact]
    public void FittedText_UsesTheCardScaleOnCards() =>
        Assert.Equal((12, 32), SizeRule.FitLimits(12, 21, boxGrowsWithText: false, Percent(200, cards: 150), Card));

    // A shop price has limits 40 to 100. Its box is as wide as the text, so nothing ever fits and the
    // game shows it one pixel below the lower limit, at 39.
    [Theory]
    [InlineData(100, 39)]
    [InlineData(150, 59)]
    [InlineData(200, 78)]
    public void TextThatSizesItsOwnBox_GrowsByThePercentage(int percent, int shown)
    {
        Assert.Equal(shown, ShownWhereTheBoxGrows(40, 100, Percent(percent), General));
    }

    [Fact]
    public void TextThatSizesItsOwnBox_TakesTheFixedSize() =>
        Assert.Equal(44, ShownWhereTheBoxGrows(40, 100, Fixed(44), General));

    // Size 0 means the default size to Godot. The text would change size back and forth without end.
    [Fact]
    public void TextThatSizesItsOwnBox_NeverGetsSizeZero() =>
        Assert.Equal(1, ShownWhereTheBoxGrows(1, 20, Normal, General));

    private static int ShownWhereTheBoxGrows(int rawMin, int rawMax, FontSettings settings, TextPlace place)
    {
        (int min, int max) = SizeRule.FitLimits(rawMin, rawMax, boxGrowsWithText: true, settings, place);

        // Only with these limits does the game use the upper one without looking at the box.
        Assert.Equal(max + 1, min);
        return max;
    }

    [Fact]
    public void Limits_StayInOrder()
    {
        FontSettings[] all = [Normal, Percent(125), Percent(300), Fixed(14), Fixed(60)];
        (int Min, int Max)[] limits = [(1, 1), (8, 28), (12, 21), (32, 32), (40, 100)];
        foreach (FontSettings settings in all)
        {
            foreach ((int rawMin, int rawMax) in limits)
            {
                (int min, int max) = SizeRule.FitLimits(rawMin, rawMax, boxGrowsWithText: false, settings, General);

                Assert.True(1 <= min && min <= max, $"{rawMin} to {rawMax} became {min} to {max} with {settings}");
            }
        }
    }

    // ---- Sizes written into the text ----

    [Theory]
    [InlineData("3[font_size=18]x4", "3[font_size=27]x4")]
    [InlineData("[center][font_size=30]Locked[/font_size][/center]", "[center][font_size=45]Locked[/font_size][/center]")]
    [InlineData("[font_size=10]a[/font_size] [font_size=20]b[/font_size]", "[font_size=15]a[/font_size] [font_size=30]b[/font_size]")]
    public void InlineSizes_AreScaledAndTheRestIsKept(string text, string expected) =>
        Assert.Equal(expected, SizeRule.ScaleInlineSizes(text, Percent(150), General));

    [Fact]
    public void InlineSizes_FollowFixedModeAndTheCardScale()
    {
        Assert.Equal("[font_size=44]x", SizeRule.ScaleInlineSizes("[font_size=18]x", Fixed(44), General));
        Assert.Equal("[font_size=27]x", SizeRule.ScaleInlineSizes("[font_size=18]x", Percent(200, cards: 150), Card));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Deal 18 damage.")]
    [InlineData("[b]18[/b] [color=#181818]x[/color]")]
    [InlineData("[font_size=big]x[/font_size]")]
    [InlineData("[font_size=]x[/font_size]")]
    [InlineData("[font_size={Size}]x[/font_size]")]
    public void TextWithoutAReadableSize_IsKept(string text) =>
        Assert.Equal(text, SizeRule.ScaleInlineSizes(text, Percent(200), General));

    [Theory]
    [InlineData("de-DE")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    public void InlineSizes_DoNotDependOnTheSystemLanguage(string culture)
    {
        using InCulture _ = new(culture);

        Assert.Equal("[font_size=36]x", SizeRule.ScaleInlineSizes("[font_size=18]x", Percent(200), General));
    }

    [Theory]
    [InlineData("3[font_size=18]x4", true)]
    [InlineData("Deal 18 damage.", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void InlineSizes_AreDetected(string? text, bool expected) => Assert.Equal(expected, SizeRule.HasInlineSizes(text));

    // ---- At 100% the game looks as it does without the mod ----

    [Fact]
    public void AtNormalSize_NothingChanges()
    {
        foreach (TextPlace place in new[] { General, Card, Excluded, new TextPlace(TextGroup.General, Room: 20) })
        {
            for (int size = 1; size <= 200; size++)
            {
                Assert.Equal(size, SizeRule.Scale(size, Normal, place));
                Assert.Equal((size, size + 10), SizeRule.FitLimits(size, size + 10, boxGrowsWithText: false, Normal, place));
                Assert.Equal(size, ShownWhereTheBoxGrows(size + 1, size + 10, Normal, place));
                Assert.Equal($"[font_size={size}]x", SizeRule.ScaleInlineSizes($"[font_size={size}]x", Normal, place));
            }
        }
    }
}
