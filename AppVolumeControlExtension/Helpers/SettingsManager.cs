using System;
using System.Linq;
using System.IO;
using Microsoft.CommandPalette.Extensions.Toolkit;


namespace AppVolumeControlExtension;

internal sealed class SettingsManager : JsonSettingsManager
{
    public static SettingsManager Instance { get; } = new();

    private SettingsManager()
    {
        string folder = Utilities.BaseSettingsPath("Microsoft.CmdPal");
        Directory.CreateDirectory(folder);
        FilePath = Path.Combine(folder, "appvolumecontrol.settings.json");
        Settings.Add(new TextSetting("prefix", "Playback key", "Symbols only, e.g. \\ ; or >", "\\"));
        Add(PlaybackAction.Play, "pl");
        Add(PlaybackAction.Pause, "pa");
        Add(PlaybackAction.Next, "ne");
        Add(PlaybackAction.Previous, "pr");

        LoadSettings();
        Settings.SettingsChanged += (_, _) => SaveSettings();
    }

    private void Add(PlaybackAction action, string code)
    {
        Settings.Add(new TextSetting($"code{action}", $"{action}: typed command", $"Type your activation key (default \\) and {code} to {action}", code));
    }

    public string Code(PlaybackAction action) =>
        (Settings.GetSetting<string>($"code{action}") ?? string.Empty).Trim();
    public string Prefix
    {
        get
        {
            string value = (Settings.GetSetting<string>("prefix") ?? string.Empty).Trim();

            bool symbolsOnly = value.Length > 0 &&
                               value.All(c => char.IsPunctuation(c) || char.IsSymbol(c));

            return symbolsOnly ? value : "\\";
        }
    }
}