using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class GogPlugin : IGameLauncherPlugin
{
    public string Id => "gog";
    public string Name => "GOG Galaxy";
    public bool IsLauncherInstalled => Launcher is not null;
    private static readonly string[] UninstallRoots = [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"];
    private static string? Launcher => PluginHelpers.FindExecutable(
        @"%ProgramFiles(x86)%\GOG Galaxy\GalaxyClient.exe", @"%ProgramFiles%\GOG Galaxy\GalaxyClient.exe");

    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default)
    {
        var games = PluginHelpers.RegistryGames(Name, "GOG", UninstallRoots)
            .Where(g => !g.Name.Contains("GOG Galaxy", StringComparison.OrdinalIgnoreCase))
            .Select(g => g with { Id = $"gog:{g.Name}", ExecutablePath = PluginHelpers.GuessGameExecutable(g.InstallPath!, g.Name) })
            .ToArray();
        return Task.FromResult<IReadOnlyCollection<InstalledGame>>(games);
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, game.ExecutablePath, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, Launcher, Name));
}
