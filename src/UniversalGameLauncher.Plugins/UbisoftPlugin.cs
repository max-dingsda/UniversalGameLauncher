using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class UbisoftPlugin : IGameLauncherPlugin
{
    public string Id => "ubisoft";
    public string Name => "Ubisoft Connect";
    public bool IsLauncherInstalled => Launcher is not null;
    private static readonly string[] Roots = [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"];
    private static string? Launcher => PluginHelpers.FindExecutable(
        @"%ProgramFiles(x86)%\Ubisoft\Ubisoft Game Launcher\UbisoftConnect.exe",
        @"%ProgramFiles%\Ubisoft\Ubisoft Game Launcher\UbisoftConnect.exe");

    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default)
    {
        var games = PluginHelpers.RegistryGames(Name, "Ubisoft", Roots)
            .Where(g => !g.Name.Contains("Ubisoft Connect", StringComparison.OrdinalIgnoreCase))
            .Select(g => g with { Id = $"ubisoft:{g.Name}", ExecutablePath = PluginHelpers.GuessGameExecutable(g.InstallPath!, g.Name) })
            .ToArray();
        return Task.FromResult<IReadOnlyCollection<InstalledGame>>(games);
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, game.ExecutablePath, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, Launcher, Name));
}
