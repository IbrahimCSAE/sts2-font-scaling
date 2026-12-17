using FontScalerMod.Scaling;
using FontScalerMod.Settings;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.StatsScreen;

namespace FontScalerMod.Patches;

/// <summary>
/// The boxes of a statistic's two lines overlap, which only works at the normal text size. This
/// moves them apart by as much as the text grows.
/// </summary>
[HarmonyPatch(typeof(NStatEntry), nameof(NStatEntry.SetBottomText))]
internal static class StatEntryPatch
{
    // Measures from stats_screen_section.tscn. The boxes have room for text of up to 37 pixels.
    private const int TextSize = 28;
    private const int LargestTextSize = 37;
    private const int Separation = -20;

    private static void Postfix(NStatEntry __instance) => Hook.Run(() =>
    {
        int size = SizeRule.Scale(TextSize, SettingsStore.Current, new TextPlace(TextGroup.General));
        if (size > TextSize && __instance.GetNodeOrNull("%BottomLabel")?.GetParent() is VBoxContainer lines)
        {
            lines.AddThemeConstantOverride("separation", Separation + Mathf.Min(size, LargestTextSize) - TextSize);
        }
    });
}
