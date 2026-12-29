using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

internal sealed partial class AppVolumePage : DynamicListPage
{
    private readonly string _appName;

    public AppVolumePage(string appName)
    {
        _appName = appName;
        Name = "Choose volume"; // label for the Enter action
        Title = appName;
        PlaceholderText = $"Volume for {appName} (0-100)";
        Icon = new IconInfo("\uE995");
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
                    Title = $"Type a volume for {_appName}",
                    Subtitle = "Enter a number from 0 to 100",
                },
            ];
        }

        return
        [
            new ListItem(new SetAppVolumeCommand(_appName, percent / 100f))
            {
                Title = $"Set {_appName} volume to {percent}%",
                Icon = new IconInfo(percent == 0 ? "\uE74F" : "\uE995"),
            },
        ];
    }
}
