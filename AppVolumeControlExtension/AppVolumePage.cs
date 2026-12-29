using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

internal sealed partial class AppVolumePage : DynamicListPage
{
    private readonly string _appName;
    private readonly string _sessionId;
    private readonly string _label;

    public AppVolumePage(string appName, string sessionId, string label)
    {
        _appName = appName;
        _sessionId = sessionId;
        _label = label;
        Name = "Choose volume"; // label for the Enter action
        Title = label;
        PlaceholderText = $"Volume for {label} (0-100)";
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
                    Title = $"Type a volume for {_label}",
                    Subtitle = "Enter a number from 0 to 100",
                },
            ];
        }

        return
        [
            new ListItem(new SetAppVolumeCommand(_appName, percent / 100f, _sessionId, _label))
            {
                Title = $"Set {_label} volume to {percent}%",
                Icon = new IconInfo(percent == 0 ? "\uE74F" : "\uE995"),
            },
        ];
    }
}