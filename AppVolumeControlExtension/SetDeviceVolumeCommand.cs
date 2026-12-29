using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NAudio.CoreAudioApi;

namespace AppVolumeControlExtension;

internal sealed partial class SetDeviceVolumeCommand : InvokableCommand
{
    private readonly float _volumeScalar;

    public SetDeviceVolumeCommand(float volumeScalar)
    {
        _volumeScalar = Math.Clamp(volumeScalar, 0.0f, 1.0f);
        Name = $"Set system volume to {(int)Math.Round(_volumeScalar * 100)}%";
    }

    public override ICommandResult Invoke()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var endpoint = device.AudioEndpointVolume;

            endpoint.MasterVolumeLevelScalar = _volumeScalar;
            endpoint.Mute = _volumeScalar <= 0.001f;

            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to set system volume: {ex.Message}");
        }
    }
}
