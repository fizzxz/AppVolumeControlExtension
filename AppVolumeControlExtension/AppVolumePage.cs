using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

internal sealed partial class AppVolumePage : DynamicListPage
{
    private readonly string _label;
    private readonly Func<float, InvokableCommand> _createCommand;

    public AppVolumePage(string label, IconInfo icon, Func<float, InvokableCommand> createCommand)
    {
        _label = label;
        _createCommand = createCommand;
        Name = "Choose volume"; // label for the Enter action
        Title = label;
        PlaceholderText = $"Volume for {label} (0-100)";
        Icon = icon;
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        RaiseItemsChanged();
    }

    public override IListItem[] GetItems()
    {
        string input = (SearchText ?? string.Empty).Trim().TrimEnd('%');

        if (!int.TryParse(input, out int percent) || percent < 0 || percent > 100)
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = $"Type a volume for {_label}",
                    Subtitle = "Enter a number from 0 to 100",
                    Icon = Icon,
                },
            ];
        }

        return
        [
            new ListItem(_createCommand(percent / 100f))
            {
                Title = $"Set {_label} volume to {percent}%",
                Icon = Icon,
            },
        ];
    }
}