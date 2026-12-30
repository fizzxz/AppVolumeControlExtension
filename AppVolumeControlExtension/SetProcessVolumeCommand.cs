using System;
using System.Diagnostics;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NAudio.CoreAudioApi;

namespace AppVolumeControlExtension;

internal sealed partial class SetProcessVolumeCommand : InvokableCommand
{
    private readonly string _appName;
    private readonly float _volume;

    public SetProcessVolumeCommand(string appName, float volume)
    {
        _appName = appName;
        _volume = volume;
        Name = "Set volume";
    }

    public override ICommandResult Invoke()
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var sessions = device.AudioSessionManager.Sessions;

        foreach (var process in Process.GetProcessesByName(_appName))
        {
            for (int i = 0; i < sessions.Count; i++)
            {
                if (sessions[i].GetProcessID != (uint)process.Id) continue;
                sessions[i].SimpleAudioVolume.Volume = _volume;
                sessions[i].SimpleAudioVolume.Mute = _volume == 0;
            }
        }

        return CommandResult.Dismiss();
    }
}