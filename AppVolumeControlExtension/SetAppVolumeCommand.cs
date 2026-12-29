using System;
using System.Diagnostics;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NAudio.CoreAudioApi;

namespace AppVolumeControlExtension;

internal sealed partial class SetAppVolumeCommand : InvokableCommand
{
    private readonly string _appName;
    private readonly float _volumeScalar;

    public SetAppVolumeCommand(string appName, float volumeScalar)
    {
        _appName = appName;
        _volumeScalar = Math.Clamp(volumeScalar, 0.0f, 1.0f);
        int percent = (int)Math.Round(_volumeScalar * 100);
        Name = $"Set {_appName} to {percent}%";
    }

    public override ICommandResult Invoke()
    {
        int updatedSessions = 0;

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                uint pid = session.GetProcessID;
                if (pid == 0)
                {
                    continue;
                }

                try
                {
                    using var process = Process.GetProcessById((int)pid);
                    if (!process.ProcessName.Equals(_appName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var vol = session.SimpleAudioVolume;
                    vol.Volume = _volumeScalar;

                    if (_volumeScalar <= 0.001f)
                    {
                        vol.Mute = true;
                    }
                    else if (vol.Mute)
                    {
                        vol.Mute = false;
                    }

                    updatedSessions++;
                }
                catch
                {
                    // Process exited while updating sessions.
                }
            }
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to set {_appName} volume: {ex.Message}");
        }

        if (updatedSessions == 0)
        {
            return CommandResult.ShowToast($"No active audio session found for {_appName}.");
        }

        return CommandResult.Dismiss();
    }
}