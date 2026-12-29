using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NAudio.CoreAudioApi;

namespace AppVolumeControlExtension;

internal sealed partial class SetAppVolumeCommand : InvokableCommand
{
    private readonly float _volumeScalar;
    private readonly string _sessionId;
    private readonly string _label;

    public SetAppVolumeCommand(string appName, float volumeScalar, string sessionId, string? label = null)
    {
        _volumeScalar = Math.Clamp(volumeScalar, 0.0f, 1.0f);
        _sessionId = sessionId;
        _label = label ?? appName;
        int percent = (int)Math.Round(_volumeScalar * 100);
        Name = $"Set {_label} to {percent}%";
    }

    public override ICommandResult Invoke()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (session.GetSessionInstanceIdentifier != _sessionId)
                {
                    continue;
                }

                var vol = session.SimpleAudioVolume;
                vol.Volume = _volumeScalar;
                vol.Mute = _volumeScalar <= 0.001f;

                return CommandResult.Dismiss();
            }
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to set {_label} volume: {ex.Message}");
        }

        return CommandResult.ShowToast($"No active audio session found for {_label}.");
    }
}
