using System;
using System.IO;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Windows.System;

namespace AppVolumeControlExtension;

internal sealed class SettingsManager : JsonSettingsManager
{
    public static SettingsManager Instance { get; } = new();

    private SettingsManager()
    {
        string folder = Utilities.BaseSettingsPath("Microsoft.CmdPal");
        Directory.CreateDirectory(folder);
        FilePath = Path.Combine(folder, "appvolumecontrol.settings.json");

        Add(PlaybackAction.Play, "pl", "ctrl+shift+l");
        Add(PlaybackAction.Pause, "pa", "ctrl+shift+u");
        Add(PlaybackAction.Next, "ne", "ctrl+shift+n");
        Add(PlaybackAction.Previous, "pr", "ctrl+shift+p");

        LoadSettings();
        Settings.SettingsChanged += (_, _) => SaveSettings();
    }

    private void Add(PlaybackAction action, string code, string shortcut)
    {
        Settings.Add(new TextSetting($"code{action}", $"{action}: typed command", $"Type \\ then this to {action}", code));
        Settings.Add(new TextSetting($"key{action}", $"{action}: shortcut", "For example ctrl+shift+n. Leave empty for none.", shortcut));
    }

    public string Code(PlaybackAction action) =>
        (Settings.GetSetting<string>($"code{action}") ?? string.Empty).Trim();

    public void ApplyShortcut(PlaybackAction action, CommandContextItem item)
    {
        bool ctrl = false, alt = false, shift = false, win = false;
        var key = VirtualKey.None;

        foreach (var part in (Settings.GetSetting<string>($"key{action}") ?? string.Empty)
            .Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl": ctrl = true; break;
                case "alt": alt = true; break;
                case "shift": shift = true; break;
                case "win": win = true; break;
                default: Enum.TryParse(part, true, out key); break;
            }
        }

        // Require a modifier so a shortcut can't swallow normal typing
        if (key != VirtualKey.None && (ctrl || alt || win))
        {
            item.RequestedShortcut = KeyChordHelpers.FromModifiers(ctrl, alt, shift, win, key);
        }
    }
}