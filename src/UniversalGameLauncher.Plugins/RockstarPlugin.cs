using Microsoft.Win32;
using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class RockstarPlugin : IGameLauncherPlugin
{
    public string Id => "rockstar";
    public string Name => "Rockstar Games";
    private static readonly LauncherDetectionInfo Detection = new()
    {
        ExecutableNames = ["Launcher.exe"],
        RegistryDisplayNames = ["Rockstar Games Launcher"],
        RegistryKeys = [@"SOFTWARE\Rockstar Games\Launcher", @"SOFTWARE\Rockstar Games"],
        KnownPaths = [@"%ProgramFiles%\Rockstar Games\Launcher\Launcher.exe", @"%ProgramFiles(x86)%\Rockstar Games\Launcher\Launcher.exe"]
    };
    public LauncherDetectionInfo DetectionInfo => Detection;
    private static string? Launcher => LauncherInstallationDetector.FindExecutable(Detection);

    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default)
    {
        var roots = new[] { @"SOFTWARE\Rockstar Games", @"SOFTWARE\WOW6432Node\Rockstar Games" };
        var games = new List<InstalledGame>();
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (var root in roots)
        {
            using var key = hive.OpenSubKey(root);
            if (key is null) continue;
            foreach (var childName in key.GetSubKeyNames())
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var child = key.OpenSubKey(childName);
                var path = PluginHelpers.Expand(child?.GetValue("InstallFolder") as string ?? child?.GetValue("InstallPath") as string);
                if (!Directory.Exists(path) || childName.Contains("Launcher", StringComparison.OrdinalIgnoreCase)) continue;
                var name = child?.GetValue("DisplayName") as string ?? childName;
                games.Add(new InstalledGame($"rockstar:{childName}", name, Name, path,
                    ExecutablePath: PluginHelpers.GuessGameExecutable(path, name)));
            }
        }
        return Task.FromResult<IReadOnlyCollection<InstalledGame>>(games.DistinctBy(g => g.Id, StringComparer.OrdinalIgnoreCase).ToArray());
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, game.ExecutablePath, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, Launcher, Name));
}
