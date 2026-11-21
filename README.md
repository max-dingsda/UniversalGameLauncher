# Universal Game Launcher (UGL)

UGL is a lightweight Windows desktop app that brings games from multiple launcher libraries together in one searchable place.

## Current features

- A compact WPF interface with search, launcher filters, library refresh, and a play button.
- A shared plugin contract in `UniversalGameLauncher.Core`.
- Built-in adapters for Steam, Rockstar Games Launcher, GOG Galaxy, Battle.net, Epic Games Launcher, and Ubisoft Connect.
- Local game discovery through launcher manifests and Windows installation records.
- Game launch support through launcher URIs or executable paths, with an option to open the associated launcher when a direct launch cannot be started.
- Runtime plugin loading from the app's `Plugins` folder, allowing additional launcher integrations to be added without changing the UI.

The first version lists games that are installed locally. Showing games assigned to an account but not installed requires separate account integrations and is not included yet.

Use **Launcher konfigurieren** in the app to review every loaded plugin and edit its launcher executable path. A valid manual path activates that plugin even when automatic detection cannot find it. Overrides are saved per Windows user under `%LOCALAPPDATA%\UniversalGameLauncher\settings.json`.

## Build and run

Requirements: Windows and the .NET 10 SDK with the Windows Desktop targeting pack.

For a simple start, double-click `Universal Game Launcher starten.bat` in the repository folder. On the first start, .NET builds the app and then opens it; later starts reuse the build. If .NET 10 is missing, the batch file shows where to install it.

Alternatively, open `UniversalGameLauncher.sln` in Visual Studio and run `UniversalGameLauncher.App`, or build the solution with `dotnet build`. The app copies the bundled provider assembly into a `Plugins` folder next to the executable.

## Adding a launcher plugin

Create a .NET class library that references `UniversalGameLauncher.Core` and implements `IGameLauncherPlugin`. Build the library and place its DLL in the app's `Plugins` folder.

To let UGL detect whether the launcher is installed, provide `DetectionInfo`. UGL checks the declared executable names against known paths, Windows App Paths, matching uninstall entries, and the declared registry keys. Plugins can still override `IsLauncherInstalled` when a launcher needs custom detection.

```csharp
public LauncherDetectionInfo DetectionInfo => new()
{
    ExecutableNames = ["ExampleLauncher.exe"],
    RegistryDisplayNames = ["Example Launcher"],
    RegistryKeys = [@"SOFTWARE\Vendor\Example"],
    KnownPaths = [@"%ProgramFiles%\Vendor\Example\ExampleLauncher.exe"]
};
```

The plugin contract provides:

- `Id` and `Name` to identify the launcher, and `IsLauncherInstalled` to report whether it is present on the current PC.
- `GetInstalledGamesAsync` to return locally installed games as `InstalledGame` records.
- `LaunchAsync` to start a game.
- `OpenLauncherAsync` to open the launcher as a fallback.

Plugins must target a compatible .NET runtime and Windows target. Plugins run inside the app process, so only install DLLs from sources you trust.

## Current limitations

Launcher storage formats and registry entries vary between installations and may change over time. The adapters use local manifests, common install locations, and Windows uninstall records, so portable or unusual installations may need additional path handling or provider-specific updates.

Windows may start a game process even when the launcher blocks it later. UGL cannot currently detect that later failure; it can open the associated launcher when the direct process start itself fails.
