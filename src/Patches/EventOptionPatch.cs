using FontScalerMod.Scaling;
using FontScalerMod.Settings;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace FontScalerMod.Patches;

/// <summary>
/// The text of an event's choice fills its box at little more than the normal size. Enlarged text
/// may also use most of the padding above and below. The button itself keeps its size, because the
/// game stores the buttons' positions for their animation before the layout could follow.
/// </summary>
[HarmonyPatch(typeof(NEventOptionButton), nameof(NEventOptionButton._Ready))]
internal static class EventOptionPatch
{
    private const int TextSize = 24;
    private const float SparePadding = 5f;

    private static void Prefix(NEventOptionButton __instance) => Hook.Run(() =>
    {
        // The buttons of ancients place their text in a container, which would undo this.
        if (SizeRule.Scale(TextSize, SettingsStore.Current, new TextPlace(TextGroup.General)) > TextSize
            && __instance.GetNodeOrNull<Control>("Text") is { } text)
        {
            text.OffsetTop -= SparePadding;
            text.OffsetBottom += SparePadding;
        }
    });
}
