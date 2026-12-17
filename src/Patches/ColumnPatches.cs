using FontScalerMod.Scaling;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens;

namespace FontScalerMod.Patches;

/// <summary>
/// Descriptions that share a panel of fixed size with other content. The text gives way before it
/// pushes that content out of the panel.
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen._Ready))]
internal static class CharacterDescriptionPatch
{
    private static void Postfix(NCharacterSelectScreen __instance) =>
        Hook.Run(() => ColumnLimit.KeepHeight(__instance, "InfoPanel/VBoxContainer", "InfoPanel/VBoxContainer/DescriptionLabel"));
}

[HarmonyPatch(typeof(NInspectRelicScreen), nameof(NInspectRelicScreen._Ready))]
internal static class RelicDescriptionPatch
{
    private static void Postfix(NInspectRelicScreen __instance) =>
        Hook.Run(() =>
        {
            ColumnLimit.KeepHeight(__instance, "%Popup/VBoxContainer", "%FlavorText");
            ColumnLimit.KeepHeight(__instance, "%Popup/VBoxContainer", "%RelicDescription", "%FlavorText");
        });
}

internal static class ColumnLimit
{
    /// <summary>Lets the text grow only as far as its column keeps the height it has in the scene.</summary>
    /// <param name="minorPath">A less important text in the same column, which gets the room that is left.</param>
    public static void KeepHeight(Node screen, NodePath columnPath, NodePath textPath, NodePath? minorPath = null)
    {
        if (screen.GetNodeOrNull<VBoxContainer>(columnPath) is { } column
            && screen.GetNodeOrNull<MegaRichTextLabel>(textPath) is { } text)
        {
            MegaRichTextLabel? minor = minorPath == null ? null : screen.GetNodeOrNull<MegaRichTextLabel>(minorPath);
            FontScaler.Constrain(text, () =>
            {
                // Asking for the height makes a text lay itself out, which the column's size depends on.
                _ = text.GetContentHeight();
                _ = minor?.GetContentHeight();
                return column.GetCombinedMinimumSize().Y <= column.OffsetBottom - column.OffsetTop;
            }, minor);
        }
    }
}
