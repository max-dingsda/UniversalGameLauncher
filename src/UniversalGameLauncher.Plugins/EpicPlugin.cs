using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.Plugins;

public sealed class EpicPlugin : IGameLauncherPlugin
{
    public string Id => "epic";
    public string Name => "Epic Games";
    private static readonly LauncherDetectionInfo Detection = new()
    {
        ExecutableNames = ["EpicGamesLauncher.exe"],
        RegistryDisplayNames = ["Epic Games Launcher"],
        RegistryKeys = [@"SOFTWARE\Epic Games\EpicGamesLauncher"],
        KnownPaths = [
            @"%ProgramFiles(x86)%\Epic Games\Launcher\Portal\Binaries\Win64\EpicGamesLauncher.exe",
            @"%ProgramFiles%\Epic Games\Launcher\Portal\Binaries\Win64\EpicGamesLauncher.exe"]
    };
    public LauncherDetectionInfo DetectionInfo => Detection;
    private static string ManifestDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
    private static string? Launcher => LauncherInstallationDetector.FindExecutable(Detection);

    public Task<IReadOnlyCollection<InstalledGame>> GetInstalledGamesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(ReadGames(ManifestDirectory, Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "com.epicgames.eglv2", "installations.jsonl"), cancellationToken));

    internal IReadOnlyCollection<InstalledGame> ReadGames(string manifestDirectory, string indexFile, CancellationToken cancellationToken)
    {
        var games = new List<InstalledGame>();
        if (Directory.Exists(manifestDirectory)) foreach (var file in Directory.EnumerateFiles(manifestDirectory, "*.item"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var json = PluginHelpers.TryReadJson(file);
            if (json is null) continue;
            var root = json.RootElement;
            var name = Get(root, "DisplayName");
            var app = Get(root, "AppName");
            var path = PluginHelpers.Expand(Get(root, "InstallLocation"));
            if (name.Length == 0 || app.Length == 0 || !Directory.Exists(path)) continue;
            var exe = PluginHelpers.Expand(Path.Combine(path, Get(root, "LaunchExecutable")));
            var uri = $"com.epicgames.launcher://apps/{Uri.EscapeDataString(app)}?action=launch&silent=true";
            games.Add(new InstalledGame($"epic:{app}", name, Name, path, uri, File.Exists(exe) ? exe : null));
        }
        if (!File.Exists(indexFile)) return games;
        var seen = games.Select(game => game.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(indexFile))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var json = System.Text.Json.JsonDocument.Parse(line);
                var root = json.RootElement;
                if (root.ValueKind != System.Text.Json.JsonValueKind.Object ||
                    !root.TryGetProperty("complete", out var complete) || complete.ValueKind != System.Text.Json.JsonValueKind.True ||
                    Get(root, "parentInstallationId").Length > 0 ||
                    !Get(root, "platform").Equals("Windows", StringComparison.OrdinalIgnoreCase)) continue;

                var app = Get(root, "artifactId");
                var path = PluginHelpers.Expand(Get(root, "dir"));
                if (string.IsNullOrWhiteSpace(app) || !Path.IsPathFullyQualified(path) || !Directory.Exists(path)) continue;
                var id = $"epic:{app}";
                if (!seen.Add(id)) continue;
                var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
                var exe = Path.Combine(path, Get(root, "launchExecutable"));
                var uri = $"com.epicgames.launcher://apps/{Uri.EscapeDataString(app)}?action=launch&silent=true";
                games.Add(new InstalledGame(id, name.Length > 0 ? name : app, Name, path, uri, File.Exists(exe) ? exe : null));
            }
            catch (System.Text.Json.JsonException) { /* Ignore a malformed or partially written record. */ }
        }
        return games;
    }
    public Task<LaunchResult> LaunchAsync(InstalledGame game, CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(game.LaunchUri, game.ExecutablePath, Name));
    public Task<LaunchResult> OpenLauncherAsync(CancellationToken cancellationToken = default) => Task.FromResult(PluginHelpers.OpenUriOrPath(null, Launcher, Name));
    private static string Get(System.Text.Json.JsonElement root, string key) => root.TryGetProperty(key, out var value) ? value.ToString() : string.Empty;
}
