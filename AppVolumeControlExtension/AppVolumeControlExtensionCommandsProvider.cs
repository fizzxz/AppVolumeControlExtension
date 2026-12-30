using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

public sealed partial class AppVolumeControlExtensionCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public AppVolumeControlExtensionCommandsProvider()
    {
        Settings = SettingsManager.Instance.Settings;

        DisplayName = "App Volume Control";
        Icon = IconHelpers.FromRelativePath("Assets\\AppIcon.png");

        _commands =
        [
            new CommandItem(new VolumePage())
            {
                Title = DisplayName,
                Icon = Icon,
                Subtitle = "Set app volume, e.g. 'vol spotify 20', or type \\ for playback",
            },
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}