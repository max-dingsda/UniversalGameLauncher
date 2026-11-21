using Microsoft.Win32;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text;
using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

internal static class PluginHelpers
{
    public static string Expand(string? path) => Environment.ExpandEnvironmentVariables((path ?? string.Empty).Trim().Trim('"'));

    public static IEnumerable<string> ReadInstallLocations(params string[] registryRoots)
    {
        foreach (var root in registryRoots)
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            using var key = hive.OpenSubKey(root);
            if (key is null) continue;
            foreach (var subName in key.GetSubKeyNames())
            {
                using var sub = key.OpenSubKey(subName);
                var location = Expand(sub?.GetValue("InstallLocation") as string ?? sub?.GetValue("InstallPath") as string);
                if (Directory.Exists(location)) yield return location;
            }
        }
    }

    public static string? FindExecutable(params string?[] candidates) =>
        candidates.Select(Expand).FirstOrDefault(File.Exists);

    public static LaunchResult OpenUriOrPath(string? uri, string? path, string launcherName)
    {
        try
        {
            var target = !string.IsNullOrWhiteSpace(uri) ? uri : path;
            if (string.IsNullOrWhiteSpace(target)) return new(false, $"{launcherName} wurde nicht gefunden.");
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return new(true, "Spiel wird gestartet.");
        }
        catch (Exception ex) { return new(false, $"Start fehlgeschlagen: {ex.Message}"); }
    }

    public static string ReadVdfValue(string text, string key)
    {
        var match = Regex.Match(text, $"\\\"{Regex.Escape(key)}\\\"\\s+\\\"([^\\\"]*)\\\"", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    public static IEnumerable<string> SteamInstallRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"C:\Program Files (x86)\Steam", @"C:\Program Files\Steam"
        };

        var views = Environment.Is64BitOperatingSystem
            ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
            : new[] { RegistryView.Registry32 };

        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (var view in views)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var steamKey = baseKey.OpenSubKey(@"SOFTWARE\Valve\Steam");
                var configured = Expand(steamKey?.GetValue("SteamPath") as string ?? steamKey?.GetValue("InstallPath") as string);
                if (!string.IsNullOrWhiteSpace(configured)) roots.Add(configured);
            }
            catch { }
        }

        return roots.Where(Directory.Exists);
    }

    public static IEnumerable<string> SteamLibraries()
    {
        foreach (var root in SteamInstallRoots())
        {
            var apps = Path.Combine(root, "steamapps");
            if (!Directory.Exists(apps)) continue;

            yield return root;
            var file = Path.Combine(apps, "libraryfolders.vdf");
            if (!File.Exists(file)) continue;

            var text = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(text, "\\\"path\\\"\\s+\\\"([^\\\"]+)\\\"", RegexOptions.IgnoreCase))
            {
                var library = Expand(match.Groups[1].Value.Replace("\\\\", "\\"));
                if (Directory.Exists(Path.Combine(library, "steamapps"))) yield return library;
            }
        }
    }


    public static InstalledGame? FromUninstallKey(RegistryKey key, string platform)
    {
        var name = key.GetValue("DisplayName") as string;
        if (string.IsNullOrWhiteSpace(name) || key.GetValue("SystemComponent")?.ToString() == "1") return null;
        var location = Expand(key.GetValue("InstallLocation") as string ?? key.GetValue("InstallPath") as string);
        if (string.IsNullOrWhiteSpace(location) || !Directory.Exists(location)) return null;
        return new InstalledGame($"{platform}:{name}", name, platform, location);
    }

    public static IEnumerable<InstalledGame> RegistryGames(string platform, string publisher, params string[] roots)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            using var uninstall = hive.OpenSubKey(root);
            if (uninstall is null) continue;
            foreach (var name in uninstall.GetSubKeyNames())
            {
                using var app = uninstall.OpenSubKey(name);
                if (app is null) continue;
                var appPublisher = app.GetValue("Publisher") as string ?? string.Empty;
                if (!appPublisher.Contains(publisher, StringComparison.OrdinalIgnoreCase)) continue;
                var game = FromUninstallKey(app, platform);
                if (game is not null && seen.Add(game.Name)) yield return game;
            }
        }
    }

    public static JsonDocument? TryReadJson(string path)
    {
        try { return JsonDocument.Parse(File.ReadAllText(path)); }
        catch { return null; }
    }

    public static string? GuessGameExecutable(string installPath, string gameName)
    {
        if (!Directory.Exists(installPath)) return null;
        var excluded = new[] { "launcher", "crash", "uninstall", "setup", "redist", "update", "helper", "service" };
        try
        {
            return Directory.EnumerateFiles(installPath, "*.exe", SearchOption.AllDirectories)
                .Where(p => !excluded.Any(word => Path.GetFileNameWithoutExtension(p).Contains(word, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(p => Path.GetFileNameWithoutExtension(p).Contains(gameName.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
                .ThenBy(p => p.Length)
                .FirstOrDefault();
        }
        catch { return null; }
    }

    public static string? FindSteamExe() => FindExecutable(SteamInstallRoots().Select(root => Path.Combine(root, "steam.exe")).ToArray());
}
