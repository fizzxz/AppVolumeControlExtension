# App Volume Control for PowerToys Command Palette

A keyboard-first PowerToys Command Palette extension to view and adjust per-application volume and control media playback in Windows without opening the Volume Mixer.

## Features

- **Quick per-app volume control:** Type `<app> <level>` (for example, `spotify 20`) and press Enter to set an app's volume directly.
- **Media playback controls:** Press `\` to open the playback page, press `\` again to search apps currently playing sound, and control playback (Play, Pause, Next, Previous).
- **Lightweight & native:** Built with .NET 10, Windows App SDK, and NAudio (`SimpleAudioVolume`).

## Requirements

- Windows 10/11 (x64)
- Microsoft PowerToys with Command Palette enabled
- Developer Mode enabled (only if building/registering from source)

## Usage

1. Open Command Palette (default: `Win + Alt + Space`).
2. Select **App Volume Control**.
3. Run the command within Command Palette.

### Adjusting Volume

1. Type an app name and target percentage (for example, `spotify 20`).
   - Partial matching works too: typing `spo 20` and pressing Enter autocompletes and changes the first highlighted application matching `spo` to `20%`.
2. Press Enter to apply the volume change.

### Controlling Playback

1. Press `\` to open the playback control page.
   - Press `\` again to search apps that are currently playing sound.
2. Highlight over an app and use **Play**, **Pause**, **Next**, or **Previous** to control playback.

## Building from Source

```powershell
# Restore and build for x64 / win-x64
dotnet restore .\AppVolumeControlExtension\AppVolumeControlExtension.csproj
dotnet build .\AppVolumeControlExtension\AppVolumeControlExtension.csproj -c Release -p:Platform=x64 -r win-x64 --no-restore
```

## Licence

Copyright (c) 2026 Fizzxz

Released under the [GNU General Public License v3.0 or later]
