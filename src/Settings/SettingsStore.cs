using System;
using Godot;

namespace FontScalerMod.Settings;

/// <summary>Holds the current settings and keeps them on disk.</summary>
internal static class SettingsStore
{
    private const string Folder = "user://mod_configs";
    private const string FilePath = Folder + "/" + ModEntry.ModId + ".cfg";

    public static FontSettings Current { get; private set; } = FontSettings.Default;

    /// <summary>Raised on the main thread after <see cref="Current"/> changed.</summary>
    public static event Action? Changed;

    public static void Load()
    {
        if (!FileAccess.FileExists(FilePath))
        {
            return;
        }

        try
        {
            Current = FontSettings.FromJson(FileAccess.GetFileAsString(FilePath));
        }
        catch (Exception ex)
        {
            DirAccess.CopyAbsolute(FilePath, FilePath + ".broken");
            ModEntry.Log.Warn($"Settings file is damaged, using defaults. A copy was kept as .broken. {ex.Message}");
        }
    }

    public static void Update(FontSettings next)
    {
        if (next == Current)
        {
            return;
        }

        Current = next;
        Save();
        Changed?.Invoke();
    }

    private static void Save()
    {
        // Write beside the real file and swap, so that a crash cannot leave half a file behind.
        const string temporary = FilePath + ".new";
        DirAccess.MakeDirRecursiveAbsolute(Folder);

        using (FileAccess? file = FileAccess.Open(temporary, FileAccess.ModeFlags.Write))
        {
            if (file == null || !file.StoreString(Current.ToJson()))
            {
                ModEntry.Log.Error($"Could not save settings: {FileAccess.GetOpenError()}");
                return;
            }
        }

        Error error = DirAccess.RenameAbsolute(temporary, FilePath);
        if (error != Error.Ok)
        {
            ModEntry.Log.Error($"Could not save settings: {error}");
        }
    }
}
