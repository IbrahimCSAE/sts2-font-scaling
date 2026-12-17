using FontScalerMod.Scaling;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;

namespace FontScalerMod.Patches;

[HarmonyPatch(typeof(MegaRichTextLabel), nameof(MegaRichTextLabel._Ready))]
internal static class MegaRichTextLabelReadyPatch
{
    private static void Postfix(MegaRichTextLabel __instance) => Hook.Run(() => FontScaler.Adopt(__instance));
}

[HarmonyPatch(typeof(MegaRichTextLabel), "AdjustFontSize")]
internal static class MegaRichTextLabelFitPatch
{
    private static void Prefix(MegaRichTextLabel __instance, out FontScaler.Fit __state) =>
        __state = Hook.Run(() => FontScaler.BeginFit(__instance), default);

    private static void Finalizer(FontScaler.Fit __state) => Hook.Run(() => FontScaler.EndFit(__state));
}

[HarmonyPatch(typeof(MegaRichTextLabel), nameof(MegaRichTextLabel.SetTextAutoSize))]
internal static class MegaRichTextLabelTextPatch
{
    private static void Prefix(MegaRichTextLabel __instance, ref string text)
    {
        string original = text;
        text = Hook.Run(() => FontScaler.OnTextSet(__instance, original), original);
    }

    private static void Postfix(MegaRichTextLabel __instance) => Hook.Run(() => FontScaler.OnTextChanged(__instance));
}
