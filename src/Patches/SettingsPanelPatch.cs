using FontScalerMod.UI;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace FontScalerMod.Patches;

/// <summary>
/// Adds the mod's settings before the panel measures itself and links its rows for controllers.
/// The main menu and the pause menu use the same screen, so this serves both.
/// </summary>
[HarmonyPatch(typeof(NSettingsPanel), nameof(NSettingsPanel._Ready))]
internal static class SettingsPanelPatch
{
    private static void Prefix(NSettingsPanel __instance)
    {
        if (__instance.Name == "GeneralSettings")
        {
            Hook.Run(() => SettingsRowBuilder.AddRows(__instance));
        }
    }
}
