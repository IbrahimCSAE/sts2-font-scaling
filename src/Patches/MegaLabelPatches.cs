using FontScalerMod.Scaling;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;

namespace FontScalerMod.Patches;

[HarmonyPatch(typeof(MegaLabel), nameof(MegaLabel._Ready))]
internal static class MegaLabelReadyPatch
{
    private static void Postfix(MegaLabel __instance) => Hook.Run(() => FontScaler.Adopt(__instance));
}

[HarmonyPatch(typeof(MegaLabel), "AdjustFontSize")]
internal static class MegaLabelFitPatch
{
    private static void Prefix(MegaLabel __instance, out FontScaler.Fit __state) =>
        __state = Hook.Run(() => FontScaler.BeginFit(__instance), default);

    private static void Finalizer(FontScaler.Fit __state) => Hook.Run(() => FontScaler.EndFit(__state));
}
