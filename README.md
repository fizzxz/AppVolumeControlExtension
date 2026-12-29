# App Volume Control for PowerToys Command Palette

A keyboard-first **PowerToys Command Palette** extension to view and adjust **per-application volume** in Windows without opening the Volume Mixer.

## Features

- **Quick per-app volume control:** Type `<app> <level>` (e.g. `spotify 20`) and press `Enter` to set an app's volume directly.
- **Lightweight & native:** Built with .NET 10, Windows App SDK, and [NAudio](https://github.com/naudio/NAudio) (`SimpleAudioVolume`).

## Requirements

- Windows 10/11 (x64)
- [Microsoft PowerToys](https://github.com/microsoft/PowerToys) with **Command Palette** enabled
- **Developer Mode** enabled (only if building/registering from source)

## Usage

1. Open Command Palette (default is: `Win + Alt + Space`).
2. Select **App Volume Control**.
3. Run the command within Command Palette
4. Type an app name and target percentage (for example, `spotify 20`).
   - Press `Enter` to autocomplete.
     - e.g. pressing 'spo 20' will change the first application highlighted with 'spo' in its name to 20%.
5. Press `Enter` to apply the volume change.

## Building from Source

```powershell
# Restore and build for x64 / win-x64
dotnet restore .\AppVolumeControlExtension\AppVolumeControlExtension.csproj
dotnet build .\AppVolumeControlExtension\AppVolumeControlExtension.csproj -p:Platform=x64 -r win-x64 --no-restore
```
## Licence
Copyright (c) 2026 Fizzxz

Released under the [GNU General Public License v3.0 or later]
