using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FontScalerMod.Scaling;
using FontScalerMod.Settings;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace FontScalerMod;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "FontScalerMod";

    internal static Logger Log { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        SettingsStore.Load();
        ApplyPatches();
        SettingsStore.Changed += FontScaler.RefreshAll;

        // Labels that became ready before mods were loaded never pass through the _Ready patches.
        FontScaler.AdoptExistingLabels();
    }

    /// <summary>
    /// Applies every patch class on its own, so that a game update which moves one target costs
    /// that one feature instead of the whole mod.
    /// </summary>
    private static void ApplyPatches()
    {
        Harmony harmony = new(ModId);
        List<string> failed = new();
        int applied = 0;

        // IsDefined does not load the attribute, which would fail here for a target type that is gone.
        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => t.IsDefined(typeof(HarmonyPatch))))
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
                applied++;
            }
            catch (Exception ex)
            {
                failed.Add(type.Name);
                Log.Error($"Patch {type.Name} could not be applied: {ex}");
            }
        }

        Log.Info(failed.Count == 0
            ? $"Ready: {applied} patches applied, {SettingsStore.Current.Describe()}"
            : $"Running with reduced features: {applied} patches applied, failed: {string.Join(", ", failed)}");
    }
}
