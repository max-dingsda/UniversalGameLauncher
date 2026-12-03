# Run with PowerShell 7 on .NET 10 after building the Debug solution.
param([string]$TempRoot = [IO.Path]::GetTempPath())
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot '../src/UniversalGameLauncher.App/bin/Debug/net10.0-windows'
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'UniversalGameLauncher.Core.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'Plugins/UniversalGameLauncher.Plugins.dll'))
$plugin = [UniversalGameLauncher.Plugins.EpicPlugin]::new()
$read = $plugin.GetType().GetMethod('ReadGames', [Reflection.BindingFlags]'Instance, NonPublic')
$fixture = Join-Path (Resolve-Path $TempRoot) ("ugl-epic-" + [guid]::NewGuid())
try {
    $game = [IO.Directory]::CreateDirectory((Join-Path $fixture 'Example Game')).FullName
    $legacy = [IO.Directory]::CreateDirectory((Join-Path $fixture 'Manifests')).FullName
    $index = Join-Path $fixture 'installations.jsonl'
    [IO.File]::WriteAllText((Join-Path $game 'game.exe'), '')
    @{ DisplayName='Older title'; AppName='legacy'; InstallLocation=$game; LaunchExecutable='game.exe' } |
        ConvertTo-Json | Set-Content (Join-Path $legacy 'legacy.item')
    $record = @{ complete=$true; platform='Windows'; artifactId='new app'; dir=$game; launchExecutable='game.exe' }
    $lines = @('{"version":1,"entries":5}', '{invalid', (ConvertTo-Json $record -Compress))
    foreach ($change in @(@{artifactId='legacy'}, @{complete=$false; artifactId='partial'},
                          @{parentInstallationId='parent'; artifactId='dlc'}, @{dir=(Join-Path $fixture 'missing'); artifactId='gone'})) {
        $copy = $record.Clone()
        foreach ($key in $change.Keys) { $copy[$key] = $change[$key] }
        $lines += ConvertTo-Json $copy -Compress
    }
    $lines | Set-Content $index
    $games = $read.Invoke($plugin, @($legacy.psobject.BaseObject, $index.psobject.BaseObject, [Threading.CancellationToken]::None))
    if ($games.Count -ne 2 -or $games[0].Name -ne 'Older title' -or $games[1].Name -ne 'Example Game' -or
        $games[1].Id -ne 'epic:new app' -or $games[1].ExecutablePath -ne (Join-Path $game 'game.exe') -or
        $games[1].LaunchUri -ne 'com.epicgames.launcher://apps/new%20app?action=launch&silent=true') { throw 'Unexpected Epic import' }
    'Epic import regression passed'
} finally {
    if ((Split-Path $fixture -Parent) -eq (Resolve-Path $TempRoot).Path -and (Test-Path -LiteralPath $fixture)) {
        Remove-Item -LiteralPath $fixture -Recurse
    }
}
