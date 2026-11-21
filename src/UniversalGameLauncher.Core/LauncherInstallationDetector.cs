using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;

namespace UniversalGameLauncher.Core;

public static class LauncherInstallationDetector
{
    private static readonly string[] UninstallRoots =
    [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
    ];

    public static string? FindExecutable(LauncherDetectionInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        if (!OperatingSystem.IsWindows()) return null;

        foreach (var path in info.KnownPaths)
        {
            var expanded = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
            if (File.Exists(expanded)) return expanded;
            foreach (var exe in info.ExecutableNames)
            {
                var candidate = Path.Combine(expanded, exe);
                if (File.Exists(candidate)) return candidate;
            }
        }

        var views = Environment.Is64BitOperatingSystem
            ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
            : new[] { RegistryView.Registry32 };

        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        foreach (var view in views)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);

                foreach (var registryKey in info.RegistryKeys)
                {
                    using var key = baseKey.OpenSubKey(registryKey);
                    var found = FindInRegistryKey(key, info.ExecutableNames);
                    if (found is not null) return found;
                }

                foreach (var exe in info.ExecutableNames)
                {
                    using var appPath = baseKey.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exe}");
                    var registeredPath = ParseExecutablePath(appPath?.GetValue(null) as string);
                    if (IsExpectedExecutable(registeredPath, exe)) return registeredPath;
                }

                foreach (var root in UninstallRoots)
                {
                    using var uninstall = baseKey.OpenSubKey(root);
                    if (uninstall is null) continue;
                    foreach (var subName in uninstall.GetSubKeyNames())
                    {
                        using var app = uninstall.OpenSubKey(subName);
                        var displayName = app?.GetValue("DisplayName") as string ?? string.Empty;
                        if (!info.RegistryDisplayNames.Any(hint => displayName.Contains(hint, StringComparison.OrdinalIgnoreCase))) continue;

                        var iconPath = ParseExecutablePath(app?.GetValue("DisplayIcon") as string);
                        if (IsOneOfExecutables(iconPath, info.ExecutableNames)) return iconPath;

                        var location = GetInstallLocation(app);
                        var found = FindInPath(location, info.ExecutableNames);
                        if (found is not null) return found;
                    }
                }
            }
            catch
            {
                // One unreadable optional registry location should not block other detection hints.
            }
        }

        return null;
    }

    [SupportedOSPlatform("windows")]
    private static string? FindInRegistryKey(RegistryKey? key, IReadOnlyCollection<string> executableNames)
    {
        if (key is null) return null;
        var found = FindInPath(GetInstallLocation(key), executableNames);
        if (found is not null) return found;
        foreach (var subName in key.GetSubKeyNames())
        {
            using var subKey = key.OpenSubKey(subName);
            found = FindInPath(GetInstallLocation(subKey), executableNames);
            if (found is not null) return found;
        }
        return null;
    }

    [SupportedOSPlatform("windows")]
    private static string GetInstallLocation(RegistryKey? key) => Environment.ExpandEnvironmentVariables(
        key?.GetValue("InstallLocation") as string
        ?? key?.GetValue("InstallPath") as string
        ?? key?.GetValue("InstallFolder") as string
        ?? key?.GetValue("Path") as string
        ?? key?.GetValue("SteamPath") as string
        ?? string.Empty).Trim().Trim('"');

    private static string? FindInPath(string path, IReadOnlyCollection<string> executableNames)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (IsOneOfExecutables(path, executableNames)) return path;
        foreach (var exe in executableNames)
        {
            var candidate = Path.Combine(path, exe);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static string? ParseExecutablePath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var match = Regex.Match(value.Trim(), "^\\\"([^\\\"]+\\.exe)\\\"|^(.+?\\.exe)(?:,\\d+)?$", RegexOptions.IgnoreCase);
        return match.Success
            ? Environment.ExpandEnvironmentVariables(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value).Trim()
            : null;
    }

    private static bool IsOneOfExecutables(string? path, IReadOnlyCollection<string> executableNames) =>
        executableNames.Any(exe => IsExpectedExecutable(path, exe));

    private static bool IsExpectedExecutable(string? path, string executableName) =>
        !string.IsNullOrWhiteSpace(path)
        && Path.GetFileName(path).Equals(executableName, StringComparison.OrdinalIgnoreCase)
        && File.Exists(path);
}
