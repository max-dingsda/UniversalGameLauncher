using System.Text.RegularExpressions;
using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class SteamPlugin : IGameLauncherPlugin
{
    public string Id => "steam";
    public string Name => "Steam";
    private static readonly LauncherDetectionInfo Detection = new()
    {
        ExecutableNames = ["steam.exe"],
        RegistryDisplayNames = ["Steam"],
        RegistryKeys = [@"SOFTWARE\Valve\Steam"],
        KnownPaths = [@"%ProgramFiles(x86)%\Steam\steam.exe", @"%ProgramFiles%\Steam\steam.exe"]
    };
    public LauncherDetectionInfo DetectionInfo => Detection;
    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default)
    {
        var games = new List<InstalledGame>();
        foreach (var library in PluginHelpers.SteamLibraries().Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var apps = Path.Combine(library, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var manifest in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var text = File.ReadAllText(manifest);
                var id = Regex.Match(Path.GetFileName(manifest), @"appmanifest_(\d+)").Groups[1].Value;
                var name = PluginHelpers.ReadVdfValue(text, "name");
                var installDir = PluginHelpers.ReadVdfValue(text, "installdir");
                if (id.Length > 0 && name.Length > 0)
                    games.Add(new InstalledGame($"steam:{id}", name, Name,
                        Path.Combine(library, "steamapps", "common", installDir), $"steam://run/{id}"));
            }
        }
        return Task.FromResult<IReadOnlyCollection<InstalledGame>>(games);
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(game.LaunchUri, null, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, LauncherInstallationDetector.FindExecutable(Detection), Name));
}
