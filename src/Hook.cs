using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace FontScalerMod;

/// <summary>
/// Runs the mod's code inside game methods. An exception that escapes from there can close the
/// game on Linux and Steam Deck, so errors are logged once per place and the game carries on.
/// </summary>
internal static class Hook
{
    private static readonly HashSet<string> Reported = new();

    public static void Run(Action action, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Report(ex, file, line);
        }
    }

    public static T Run<T>(Func<T> action, T fallback, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        try
        {
            return action();
        }
        catch (Exception ex)
        {
            Report(ex, file, line);
            return fallback;
        }
    }

    private static void Report(Exception ex, string file, int line)
    {
        if (Reported.Add($"{file}:{line}"))
        {
            ModEntry.Log.Error($"Part of Font Scaler did not work here. This is reported once. {ex}");
        }
    }
}
