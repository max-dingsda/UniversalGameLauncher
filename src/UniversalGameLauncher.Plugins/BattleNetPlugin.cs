using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class BattleNetPlugin : IGameLauncherPlugin
{
    public string Id => "battlenet";
    public string Name => "Battle.net";
    private static readonly LauncherDetectionInfo Detection = new()
    {
        ExecutableNames = ["Battle.net.exe"],
        RegistryDisplayNames = ["Battle.net"],
        KnownPaths = [@"%ProgramFiles(x86)%\Battle.net\Battle.net.exe", @"%ProgramFiles%\Battle.net\Battle.net.exe"]
    };
    public LauncherDetectionInfo DetectionInfo => Detection;
    private static readonly string[] Roots = [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"];
    private static string? Launcher => LauncherInstallationDetector.FindExecutable(Detection);

    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default)
    {
        var names = new[] { "World of Warcraft", "Diablo", "Overwatch", "StarCraft", "Warcraft", "Hearthstone", "Call of Duty" };
        var games = PluginHelpers.RegistryGames(Name, "Blizzard", Roots)
            .Where(g => names.Any(n => g.Name.Contains(n, StringComparison.OrdinalIgnoreCase)))
            .Select(g => g with { Id = $"battlenet:{g.Name}", ExecutablePath = PluginHelpers.GuessGameExecutable(g.InstallPath!, g.Name) })
            .ToArray();
        return Task.FromResult<IReadOnlyCollection<InstalledGame>>(games);
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, game.ExecutablePath, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, Launcher, Name));
}
