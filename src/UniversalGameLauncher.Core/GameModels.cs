namespace UniversalGameLauncher.Core;

public sealed record InstalledGame(
    string Id,
    string Name,
    string Platform,
    string? InstallPath = null,
    string? LaunchUri = null,
    string? ExecutablePath = null,
    string? CoverPath = null);

public sealed record LaunchResult(bool StartedGame, string Message);

public interface IGameLauncherPlugin
{
    string Id { get; }
    string Name { get; }
    bool IsLauncherInstalled { get; }
    Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default);
    Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default);
    Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default);
}
