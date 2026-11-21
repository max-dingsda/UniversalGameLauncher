@echo off
setlocal
title Universal Game Launcher

cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo .NET wurde nicht gefunden.
    echo Bitte installiere das .NET 10 SDK und starte diese Datei danach erneut.
    echo Download: https://dotnet.microsoft.com/download/dotnet/10.0
    echo.
    pause
    exit /b 1
)

dotnet run --project "%~dp0src\UniversalGameLauncher.App\UniversalGameLauncher.App.csproj" --configuration Release
if errorlevel 1 (
    echo.
    echo Der Universal Game Launcher konnte nicht gestartet werden.
    echo Die Meldung oben enthaelt weitere Informationen.
    pause
    exit /b 1
)

endlocal
