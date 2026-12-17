using System.Linq;
using FontScalerMod.Scaling;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace FontScalerMod.Patches;

/// <summary>Sizes that the game or another mod sets from code.</summary>
[HarmonyPatch(typeof(Control), nameof(Control.AddThemeFontSizeOverride))]
internal static class SizeOverridePatch
{
    private static void Prefix(Control __instance, StringName name, ref int fontSize)
    {
        int requested = fontSize;
        fontSize = Hook.Run(() => FontScaler.OnSizeOverride(__instance, name, requested), requested);
    }
}

[HarmonyPatch(typeof(Control), nameof(Control.RemoveThemeFontSizeOverride))]
internal static class SizeOverrideRemovedPatch
{
    private static void Postfix(Control __instance, StringName name) =>
        Hook.Run(() => FontScaler.OnSizeOverrideRemoved(__instance, name));
}

[HarmonyPatch(typeof(NMegaLineEdit), nameof(NMegaLineEdit._Ready))]
internal static class LineEditReadyPatch
{
    private static void Postfix(Control __instance) => Hook.Run(() => FontScaler.Adopt(__instance));
}

/// <summary>This class is a TextEdit up to v0.111 and a wrapper around one from v0.115.</summary>
[HarmonyPatch(typeof(NMegaTextEdit), nameof(NMegaTextEdit._Ready))]
internal static class TextEditReadyPatch
{
    private static void Postfix(Control __instance) => Hook.Run(() =>
    {
        Control? editor = __instance as TextEdit ?? __instance.GetChildren().OfType<TextEdit>().FirstOrDefault();
        if (editor != null)
        {
            FontScaler.Adopt(editor);
        }
    });
}
