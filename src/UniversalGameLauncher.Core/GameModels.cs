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

public sealed record LauncherDetectionInfo
{
    public IReadOnlyCollection<string> ExecutableNames { get; init; } = [];
    public IReadOnlyCollection<string> RegistryDisplayNames { get; init; } = [];
    public IReadOnlyCollection<string> RegistryKeys { get; init; } = [];
    public IReadOnlyCollection<string> KnownPaths { get; init; } = [];
}

public interface IGameLauncherPlugin
{
    string Id { get; }
    string Name { get; }
    LauncherDetectionInfo? DetectionInfo => null;
    bool IsLauncherInstalled => DetectionInfo is { } info && LauncherInstallationDetector.FindExecutable(info) is not null;
    Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default);
    Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default);
    Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default);
}
