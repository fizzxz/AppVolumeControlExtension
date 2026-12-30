using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace AppVolumeControlExtension;

internal sealed partial class VolumePage : DynamicListPage
{
    // Rows are reused between keystrokes so the highlight stays on the same one
    private readonly Dictionary<string, (ListItem Item, ICommand Prompt)> _rows = new();

    private readonly Dictionary<string, ListItem> _playbackRows = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _pausedHere = new(StringComparer.OrdinalIgnoreCase);

    public VolumePage()
    {
        Title = "App Volume Control";
        PlaceholderText = "Type an app name and press Enter, or 'spotify 20'";
        Icon = IconHelpers.FromRelativePath("Assets\\AppIcon.png");
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        RaiseItemsChanged(-2); // -2 = keep the current selection
    }

    public override IListItem[] GetItems()
    {
        // A leading \ switches to playback commands: no app search, no volume
        string text = SearchText ?? string.Empty;
        bool playbackMode = text.StartsWith('\\');

        var (parsedVolume, appFilter) = ParseVolumeQuery(playbackMode ? string.Empty : text);

        var groupedSessions = new Dictionary<string, List<(uint Pid, string SessionId, float VolumePercent, bool Audible)>>(
            StringComparer.OrdinalIgnoreCase);

        float devicePercent = 0;
        string deviceName = string.Empty;

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            devicePercent = device.AudioEndpointVolume.MasterVolumeLevelScalar * 100f;
            deviceName = device.FriendlyName;
            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                uint pid = session.GetProcessID;
                if (pid == 0 || session.State == AudioSessionState.AudioSessionStateExpired)
                {
                    continue;
                }

                try
                {
                    using var process = Process.GetProcessById((int)pid);
                    string processName = process.ProcessName;

                    if (!string.IsNullOrWhiteSpace(appFilter) &&
                        !processName.Contains(appFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    float currentPercent = session.SimpleAudioVolume.Volume * 100f;

                    if (!groupedSessions.TryGetValue(processName, out var list))
                    {
                        list = [];
                        groupedSessions[processName] = list;
                    }

                    bool audible = session.AudioMeterInformation.MasterPeakValue > 0.0001f;

                    list.Add((pid, session.GetSessionInstanceIdentifier, currentPercent, audible));
                }
                catch
                {
                    // Process exited while enumerating.
                }
            }
        }
        catch (Exception ex)
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = "Unable to read audio sessions",
                    Subtitle = ex.Message,
                    Icon = new IconInfo("\uE783"),
                },
            ];
        }

        if (playbackMode)
        {
            return PlaybackItems(
                text[1..].Trim(),
                groupedSessions.ToDictionary(g => g.Key, g => (g.Value.Any(x => x.Audible), (int)g.Value[0].Pid)));
        }

        var items = new List<IListItem>();

        // Apps whose names start with the typed text come first
        var ordered = groupedSessions
            .OrderByDescending(k => k.Key.StartsWith(appFilter, StringComparison.OrdinalIgnoreCase))
            .ThenBy(k => k.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var entry in ordered)
        {
            // One row per audio session, in a stable order so numbering doesn't jump
            var appSessions = entry.Value
                .OrderBy(x => x.Pid)
                .ThenBy(x => x.SessionId, StringComparer.Ordinal)
                .ToList();

            for (int n = 0; n < appSessions.Count; n++)
            {
                var (pid, sessionId, volumePercent, audible) = appSessions[n];
                string appName = entry.Key;
                string label = n == 0 ? appName : $"{appName} ({n + 1})";

                var appRow = GetRow(
                    key: $"{sessionId}|{label}",
                    label: label,
                    subtitle: $"Current: {(int)Math.Round(volumePercent)}% • PID {pid}",
                    getIcon: () => AppIcons.ForProcess((int)pid),
                    createCommand: v => new SetAppVolumeCommand(appName, v, sessionId, label),
                    typedVolume: parsedVolume);

                appRow.Tags = audible ? [new Tag("Playing")] : [];
                appRow.MoreCommands = ShortcutCommands(appName, audible);

                items.Add(appRow);
            }
        }

        // Overall output device: "system 30", "master 30" or "device 30"
        if ("system volume master device".Contains(appFilter, StringComparison.OrdinalIgnoreCase))
        {
            var row = GetRow(
                key: "system",
                label: "System volume",
                subtitle: $"Current: {(int)Math.Round(devicePercent)}% • {deviceName}",
                getIcon: () => new IconInfo("\uE7F5"),
                createCommand: v => new SetDeviceVolumeCommand(v),
                typedVolume: parsedVolume);

            // Top of the full list, but below apps when you're searching for one
            items.Insert(string.IsNullOrEmpty(appFilter) ? 0 : items.Count, row);
        }

        return items.ToArray();
    }

    // input is everything after the first \, e.g. "pa" or "pa\spot"
    private IListItem[] PlaybackItems(string input, Dictionary<string, (bool Audible, int Pid)> apps)
    {
        // Text before a second \ is the command; text after it searches the apps
        var parts = input.Split('\\', 2, StringSplitOptions.TrimEntries);
        string typed = parts[0];
        string search = parts.Length > 1 ? parts[1] : string.Empty;

        PlaybackAction? chosen = null;
        foreach (var action in Enum.GetValues<PlaybackAction>())
        {
            bool isCode = typed.Equals(SettingsManager.Instance.Code(action), StringComparison.OrdinalIgnoreCase);
            bool isWord = typed.Length >= 2 && action.ToString().StartsWith(typed, StringComparison.OrdinalIgnoreCase);

            if (typed.Length > 0 && (isCode || isWord))
            {
                chosen = action;
                break;
            }
        }

        string help = string.Join(" • ", Enum.GetValues<PlaybackAction>()
            .Select(x => $"{SettingsManager.Instance.Code(x)} = {x}"));

        var items = new List<IListItem>();

        // Apps making sound, plus ones paused from here so they can be resumed
        foreach (var (appName, state) in apps
            .Where(a => a.Value.Audible || _pausedHere.Contains(a.Key))
            .Where(a => a.Key.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Key, StringComparer.OrdinalIgnoreCase))
        {
            // With no command typed, Enter toggles
            var action = chosen ?? (state.Audible ? PlaybackAction.Pause : PlaybackAction.Play);

            if (!_playbackRows.TryGetValue(appName, out var row))
            {
                row = new ListItem(new NoOpCommand()) { Icon = AppIcons.ForProcess(state.Pid) };
                _playbackRows[appName] = row;
            }

            row.Command = new PlaybackCommand(appName, action, state.Audible, () =>
            {
                if (action == PlaybackAction.Pause)
                {
                    _pausedHere.Add(appName);
                }
                else if (action == PlaybackAction.Play)
                {
                    _pausedHere.Remove(appName);
                }

                RaiseItemsChanged(-2);
            });
            row.Title = chosen is null ? appName : $"{chosen} {appName}";
            row.Subtitle = help;
            row.Tags = [new Tag(state.Audible ? "Playing" : "Paused")];
            items.Add(row);
        }

        if (items.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand()) { Title = "Nothing is playing", Subtitle = help });
        }

        return items.ToArray();
    }

    private IContextItem[] ShortcutCommands(string appName, bool audible)
    {
        return Enum.GetValues<PlaybackAction>()
            .Select(action =>
            {
                var item = new CommandContextItem(
                    new PlaybackCommand(appName, action, audible, () => RaiseItemsChanged(-2)));
                SettingsManager.Instance.ApplyShortcut(action, item);
                return (IContextItem)item;
            })
            .ToArray();
    }

    private ListItem GetRow(
        string key,
        string label,
        string subtitle,
        Func<IconInfo> getIcon,
        Func<float, InvokableCommand> createCommand,
        float? typedVolume)
    {
        if (!_rows.TryGetValue(key, out var row))
        {
            var icon = getIcon();
            var prompt = new AppVolumePage(label, icon, createCommand);
            row = (new ListItem(prompt) { Icon = icon }, prompt);
            _rows[key] = row;
        }

        row.Item.Subtitle = subtitle;

        if (typedVolume is float volume)
        {
            // Number typed: Enter sets it straight away
            row.Item.Command = createCommand(volume);
            row.Item.Title = $"Set {label} volume to {(int)Math.Round(volume * 100)}%";
        }
        else
        {
            // No number yet: Enter opens the prompt
            row.Item.Command = row.Prompt;
            row.Item.Title = label;
        }

        return row.Item;
    }

    private static (float? volumeScalar, string appFilter) ParseVolumeQuery(string rawQuery)
    {
        var tokens = rawQuery
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        if (tokens.Count == 0)
        {
            return (null, string.Empty);
        }

        if (tokens[0].Equals("vol", StringComparison.OrdinalIgnoreCase) ||
            tokens[0].Equals("volume", StringComparison.OrdinalIgnoreCase))
        {
            tokens.RemoveAt(0);
        }

        int? parsedPercent = null;
        int percentTokenIndex = -1;

        for (int i = 0; i < tokens.Count; i++)
        {
            string cleaned = tokens[i].TrimEnd('%');
            if (int.TryParse(cleaned, out int value) && value >= 0 && value <= 100)
            {
                parsedPercent = value;
                percentTokenIndex = i;
                break;
            }
        }

        if (percentTokenIndex >= 0)
        {
            tokens.RemoveAt(percentTokenIndex);
        }

        string appFilter = string.Join(" ", tokens);
        float? volumeScalar = parsedPercent.HasValue ? parsedPercent.Value / 100f : null;

        return (volumeScalar, appFilter);
    }
}