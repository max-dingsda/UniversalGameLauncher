using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.App;

public partial class MainWindow : Window
{
    private static readonly Dictionary<string, Brush> PlatformColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Steam"] = new SolidColorBrush(Color.FromRgb(0x7B, 0xA4, 0xD8)),
        ["Epic Games"] = new SolidColorBrush(Color.FromRgb(0xD6, 0xD8, 0xE0)),
        ["GOG Galaxy"] = new SolidColorBrush(Color.FromRgb(0xD9, 0x58, 0x74)),
        ["Rockstar Games"] = new SolidColorBrush(Color.FromRgb(0xF0, 0xB7, 0x47)),
        ["Battle.net"] = new SolidColorBrush(Color.FromRgb(0x46, 0xB5, 0xE8)),
        ["Ubisoft Connect"] = new SolidColorBrush(Color.FromRgb(0x8A, 0x9A, 0xFF))
    };

    private readonly List<IGameLauncherPlugin> _plugins = [];
    private readonly List<IGameLauncherPlugin> _activePlugins = [];
    private readonly ObservableCollection<GameRow> _visibleGames = [];
    private LauncherSettings _settings;
    private List<GameRow> _allGames = [];
    private string? _platformFilter;
    private bool _isLoading;

    public MainWindow()
    {
        InitializeComponent();
        _settings = LauncherSettingsStore.Load();
        GameList.ItemsSource = _visibleGames;
        Loaded += async (_, _) => await LoadLibraryAsync();
    }

    private async Task LoadLibraryAsync()
    {
        if (_isLoading) return;
        _isLoading = true;
        FooterStatus.Text = "Spielebibliotheken werden gelesen …";
        try
        {
            if (_plugins.Count == 0) LoadPlugins();

            _activePlugins.Clear();
            foreach (var plugin in _plugins)
            {
                try
                {
                    if (IsPluginInstalled(plugin)) _activePlugins.Add(plugin);
                }
                catch { /* A failing availability check does not block other launchers. */ }
            }

            var rows = new List<GameRow>();
            foreach (var plugin in _activePlugins)
            {
                try
                {
                    var games = await plugin.GetInstalledGamesAsync();
                    rows.AddRange(games.Select(g => new GameRow(g, plugin)));
                }
                catch (Exception ex) { FooterStatus.Text = $"{plugin.Name}: {ex.Message}"; }
            }
            _allGames = rows.DistinctBy(g => $"{g.Game.Platform}|{g.Game.Id}", StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Game.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            BuildPlatformFilters();
            ApplyFilters();
            PluginStatus.Text = $"{_activePlugins.Count} Launcher erkannt\n{_plugins.Count} Plugins verfügbar";
            FooterStatus.Text = $"Zuletzt aktualisiert: {DateTime.Now:HH:mm} · {_activePlugins.Count} Launcher erkannt";
        }
        finally { _isLoading = false; }
    }

    private void LoadPlugins()
    {
        var pluginDirectory = Path.Combine(AppContext.BaseDirectory, "Plugins");
        if (!Directory.Exists(pluginDirectory)) Directory.CreateDirectory(pluginDirectory);
        foreach (var file in Directory.EnumerateFiles(pluginDirectory, "*.dll"))
        {
            try
            {
                var assembly = Assembly.LoadFrom(file);
                foreach (var type in assembly.GetExportedTypes().Where(t => !t.IsAbstract && typeof(IGameLauncherPlugin).IsAssignableFrom(t)))
                    if (Activator.CreateInstance(type) is IGameLauncherPlugin plugin) _plugins.Add(plugin);
            }
            catch { /* An invalid optional plugin does not block the rest of the library. */ }
        }
        PluginStatus.Text = $"{_plugins.Count} Plugins verfügbar";
    }

    private void BuildPlatformFilters()
    {
        var platforms = _activePlugins.Select(p => p.Name).OrderBy(n => n).ToList();
        PlatformList.ItemsSource = platforms.Select(name => new PlatformEntry(name, $"●   {name}")).ToArray();
    }

    private bool IsPluginInstalled(IGameLauncherPlugin plugin)
    {
        if (_settings.LauncherPathOverrides.TryGetValue(plugin.Id, out var path) && File.Exists(LauncherSettingsStore.NormalizePath(path))) return true;
        return plugin.IsLauncherInstalled;
    }

    private static Brush GetPlatformColor(string platform) => PlatformColors.GetValueOrDefault(platform, Brushes.MediumPurple);

    private void ApplyFilters()
    {
        var query = SearchBox.Text.Trim();
        var filtered = _allGames.Where(row =>
            (_platformFilter is null || row.Game.Platform.Equals(_platformFilter, StringComparison.OrdinalIgnoreCase)) &&
            (query.Length == 0 || row.Game.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) || row.Game.Platform.Contains(query, StringComparison.CurrentCultureIgnoreCase)));
        _visibleGames.Clear();
        foreach (var row in filtered) _visibleGames.Add(row);
        CountText.Text = _visibleGames.Count.ToString();
        EmptyState.Visibility = _visibleGames.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadLibraryAsync();
    private async void LauncherSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_plugins.Count == 0) LoadPlugins();
        var dialog = new LauncherSettingsWindow(_plugins, _settings.LauncherPathOverrides) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _settings.LauncherPathOverrides = dialog.LauncherPathOverrides;
            LauncherSettingsStore.Save(_settings);
            await LoadLibraryAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Die Launcher-Einstellungen konnten nicht gespeichert werden.\n\n{ex.Message}", "Speichern fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) { if (GameList is not null) ApplyFilters(); }
    private void AllGames_Click(object sender, RoutedEventArgs e) { _platformFilter = null; ApplyFilters(); }
    private void Platform_Click(object sender, RoutedEventArgs e) { _platformFilter = (sender as Button)?.Tag as string; ApplyFilters(); }
    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not GameRow row) return;
        var result = await row.Plugin.LaunchAsync(row.Game);
        if (!result.StartedGame)
        {
            var fallback = _settings.LauncherPathOverrides.TryGetValue(row.Plugin.Id, out var configuredPath)
                && File.Exists(LauncherSettingsStore.NormalizePath(configuredPath))
                    ? OpenConfiguredLauncher(LauncherSettingsStore.NormalizePath(configuredPath), row.Plugin.Name)
                    : await row.Plugin.OpenLauncherAsync();
            FooterStatus.Text = fallback.StartedGame
                ? $"Spielstart nicht verfügbar. {row.Plugin.Name} wurde geöffnet."
                : $"{result.Message} {fallback.Message}";
        }
        else FooterStatus.Text = $"{row.Game.Name} wird gestartet …";
    }

    private static LaunchResult OpenConfiguredLauncher(string path, string name)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            return new LaunchResult(true, $"{name} wird gestartet.");
        }
        catch (Exception ex) { return new LaunchResult(false, $"Start fehlgeschlagen: {ex.Message}"); }
    }

    private sealed record PlatformEntry(string Name, string Label)
    {
        public Brush Color => GetPlatformColor(Name);
    }
    public sealed class GameRow
    {
        public InstalledGame Game { get; }
        public IGameLauncherPlugin Plugin { get; }
        public string Name => Game.Name;
        public string Platform => Game.Platform;
        public string? InstallPath => Game.InstallPath?.Replace('/', '\\');
        public Brush PlatformColor => GetPlatformColor(Platform);
        public GameRow(InstalledGame game, IGameLauncherPlugin plugin) { Game = game; Plugin = plugin; }
    }
}
