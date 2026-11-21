using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using UniversalGameLauncher.Core;

namespace UniversalGameLauncher.App;

public partial class LauncherSettingsWindow : Window
{
    private readonly ObservableCollection<LauncherSettingRow> _rows;
    public Dictionary<string, string> LauncherPathOverrides { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    public LauncherSettingsWindow(IEnumerable<IGameLauncherPlugin> plugins, IReadOnlyDictionary<string, string> overrides)
    {
        InitializeComponent();
        _rows = new ObservableCollection<LauncherSettingRow>(plugins
            .OrderBy(plugin => plugin.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(plugin => CreateRow(plugin, overrides)));
        PluginRows.ItemsSource = _rows;
    }

    private static LauncherSettingRow CreateRow(IGameLauncherPlugin plugin, IReadOnlyDictionary<string, string> overrides)
    {
        string? detectedPath = null;
        try
        {
            if (plugin.DetectionInfo is { } detectionInfo)
                detectedPath = LauncherInstallationDetector.FindExecutable(detectionInfo);
        }
        catch { }

        bool pluginReportsInstalled = false;
        try { pluginReportsInstalled = plugin.IsLauncherInstalled; }
        catch { }

        overrides.TryGetValue(plugin.Id, out var configuredPath);
        var isInstalled = (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(LauncherSettingsStore.NormalizePath(configuredPath)))
            || detectedPath is not null
            || pluginReportsInstalled;

        return new LauncherSettingRow
        {
            Id = plugin.Id,
            Name = plugin.Name,
            Status = isInstalled ? "Installiert / erkannt" : "Nicht erkannt",
            DetectionHint = detectedPath ?? (pluginReportsInstalled ? "Automatisch durch Plugin erkannt" : "Kein automatischer Pfad gefunden"),
            DetectedPath = detectedPath,
            ConfiguredPath = configuredPath ?? detectedPath ?? string.Empty
        };
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LauncherSettingRow row) return;
        var dialog = new OpenFileDialog
        {
            Title = $"Launcher-Programm für {row.Name} auswählen",
            Filter = "Programme (*.exe)|*.exe|Alle Dateien (*.*)|*.*",
            CheckFileExists = true,
            FileName = row.ConfiguredPath
        };
        if (dialog.ShowDialog(this) == true) row.ConfiguredPath = dialog.FileName;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        LauncherPathOverrides = _rows
            .Where(row => !string.IsNullOrWhiteSpace(row.ConfiguredPath)
                && !string.Equals(LauncherSettingsStore.NormalizePath(row.ConfiguredPath), row.DetectedPath, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(row => row.Id, row => row.ConfiguredPath.Trim().Trim('"'), StringComparer.OrdinalIgnoreCase);
        DialogResult = true;
    }

    public sealed class LauncherSettingRow : INotifyPropertyChanged
    {
        private string _configuredPath = string.Empty;
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string DetectionHint { get; init; } = string.Empty;
        public string? DetectedPath { get; init; }
        public string ConfiguredPath
        {
            get => _configuredPath;
            set
            {
                if (_configuredPath == value) return;
                _configuredPath = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ConfiguredPath)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
