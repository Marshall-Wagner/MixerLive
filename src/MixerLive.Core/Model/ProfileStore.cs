using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MixerLive.Core.Logging;

namespace MixerLive.Core.Model;

/// <summary>
/// Loads and saves the active profile and app settings as JSON under %APPDATA%\MixerLive.
/// Each save is forced onto the disk before it replaces the old file, and the file it replaces is kept
/// as a backup (profile.json.bak, settings.json.bak) for when a power cut damages the newest one.
/// </summary>
public static class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly UTF8Encoding Utf8NoBom = new(false);
    internal const string BackupSuffix = ".bak";

    internal const string ProfileWhat = "mixer (devices, faders, routing and EQ)";
    internal const string ProfileFallback = "an empty mixer";
    internal const string SettingsWhat = "settings (Audio settings, theme, lock and start options)";
    internal const string SettingsFallback = "the default settings";

    public static string AppDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MixerLive");

    public static string ProfilePath => Path.Combine(AppDataDirectory, "profile.json");
    public static string SettingsPath => Path.Combine(AppDataDirectory, "settings.json");

    /// <summary>
    /// When set (test and snapshot sessions), the active profile and settings are never written,
    /// so a second instance cannot overwrite what the running mixer saved. Explicit "Save as" still works.
    /// </summary>
    public static bool ReadOnly { get; set; }

    /// <summary>
    /// Problems found while loading the saved mixer or settings, worded for the user. The app shows them
    /// after starting, so a damaged file never silently turns into an empty mixer.
    /// </summary>
    public static List<string> LoadProblems { get; } = new();

    /// <summary>The saved mixer, or with a path, a profile file the user picked.</summary>
    public static MixerProfile? LoadProfile(string? path = null)
        => path != null ? ReadProfile(path) : LoadWithBackup(ProfilePath, ProfileWhat, ProfileFallback, ReadProfile);

    internal static MixerProfile? ReadProfile(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var p = JsonSerializer.Deserialize<MixerProfile>(File.ReadAllText(path), JsonOptions);
            p?.Normalize();
            return p;
        }
        catch (Exception ex)
        {
            Log.Error($"Could not load profile '{path}'", ex);
            return null;
        }
    }

    public static void SaveProfile(MixerProfile profile, string? path = null)
    {
        if (ReadOnly && path == null) return;
        string target = path ?? ProfilePath;
        try
        {
            // Only the saved mixer keeps a backup. An exported file in Documents gets no .bak next to it.
            WriteSafely(target, JsonSerializer.Serialize(profile, JsonOptions), keepBackup: path == null);
        }
        catch (Exception ex)
        {
            Log.Error($"Could not save profile '{target}'", ex);
        }
    }

    public static AppSettings LoadSettings()
        => LoadWithBackup(SettingsPath, SettingsWhat, SettingsFallback, ReadSettings) ?? new AppSettings();

    internal static AppSettings? ReadSettings(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) : null;
        }
        catch (Exception ex)
        {
            Log.Error($"Could not load settings '{path}'", ex);
            return null;
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        if (ReadOnly) return;
        try
        {
            WriteSafely(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions), keepBackup: true);
        }
        catch (Exception ex)
        {
            Log.Error("Could not save settings", ex);
        }
    }

    /// <summary>
    /// Writes through a temp file that is forced onto the disk before it replaces the old file. A power cut
    /// then leaves either the old file or the new one, never a half-written one. Windows can otherwise keep
    /// the new data in memory for a while, and a power cut in that time left a profile.json full of zeros.
    /// With <paramref name="keepBackup"/> the replaced file becomes name.bak.
    /// </summary>
    internal static void WriteSafely(string path, string text, bool keepBackup)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            fs.Write(Utf8NoBom.GetBytes(text));
            fs.Flush(flushToDisk: true);
        }
        if (keepBackup && File.Exists(path))
            File.Replace(tmp, path, path + BackupSuffix, ignoreMetadataErrors: true);
        else
            File.Move(tmp, path, overwrite: true);
    }

    /// <summary>
    /// Reads one of the files MixerLive saves by itself. If it is damaged or missing but its backup (the save
    /// before) can be read, the backup is used and copied back in place. Either way the user is told.
    /// </summary>
    internal static T? LoadWithBackup<T>(string path, string what, string fallback, Func<string, T?> read) where T : class
    {
        var value = read(path);
        if (value != null) return value;

        string backup = path + BackupSuffix;
        bool damaged = File.Exists(path);
        if (!damaged && !File.Exists(backup)) return null;   // nothing saved yet: first start

        string why = $"Your saved {what} could not be read, probably because the PC lost power while MixerLive was saving it.";
        value = read(backup);
        if (value == null)
        {
            Log.Warn($"{Path.GetFileName(path)} cannot be read and has no usable backup. Starting with {fallback}.");
            LoadProblems.Add($"{why} There was no usable backup, so MixerLive started with {fallback}.");
            return null;
        }

        Log.Warn($"{Path.GetFileName(path)} is {(damaged ? "damaged" : "missing")}. Loaded {Path.GetFileName(backup)} instead.");
        LoadProblems.Add($"{why} MixerLive loaded the copy from the save before, so your last change may be missing.");
        if (!ReadOnly)
        {
            // Put the backup back in place, so the next save does not turn the damaged file into the backup.
            try
            {
                File.Copy(backup, path, overwrite: true);
            }
            catch (Exception ex)
            {
                Log.Error($"Could not restore {Path.GetFileName(path)} from its backup", ex);
            }
        }
        return value;
    }

    /// <summary>Deep copy via JSON round trip (profiles are small).</summary>
    public static MixerProfile Clone(MixerProfile profile)
    {
        var copy = JsonSerializer.Deserialize<MixerProfile>(JsonSerializer.Serialize(profile, JsonOptions), JsonOptions)!;
        copy.Normalize();
        return copy;
    }
}
