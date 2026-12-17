using FontScalerMod.Scaling;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace FontScalerMod.Patches;

/// <summary>
/// The choices of an event stand below its story text. This keeps a long story from pushing them
/// off the screen, where nobody could pick them.
/// </summary>
[HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.AddOptions))]
internal static class EventLayoutPatch
{
    private const float BottomMargin = 24f;

    private static void Postfix(NEventLayout __instance) => Hook.Run(() =>
    {
        if (__instance.GetNodeOrNull<MegaRichTextLabel>("%EventDescription") is { } story
            && story.GetParent() is VBoxContainer column)
        {
            FontScaler.Constrain(story, () => EndsOnScreen(column, story));
        }
    });

    private static bool EndsOnScreen(VBoxContainer column, MegaRichTextLabel story)
    {
        // Asking for the height makes the text lay itself out, which the column's size depends on.
        _ = story.GetContentHeight();
        float bottom = column.GlobalPosition.Y + column.GetCombinedMinimumSize().Y;
        return bottom <= column.GetViewportRect().Size.Y - BottomMargin;
    }
}
