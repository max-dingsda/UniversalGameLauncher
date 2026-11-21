using System.IO;
using System.Text.Json;

namespace UniversalGameLauncher.App;

internal sealed class LauncherSettings
{
    public Dictionary<string, string> LauncherPathOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal static class LauncherSettingsStore
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "UniversalGameLauncher",
        "settings.json");

    public static LauncherSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new LauncherSettings();
            var settings = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(SettingsPath)) ?? new LauncherSettings();
            settings.LauncherPathOverrides = new Dictionary<string, string>(settings.LauncherPathOverrides, StringComparer.OrdinalIgnoreCase);
            return settings;
        }
        catch { return new LauncherSettings(); }
    }

    public static string NormalizePath(string path) => Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));

    public static void Save(LauncherSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }
}
