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
    public VolumePage()
    {
        Title = "App Volume Control";
        PlaceholderText = "Start typing an apps name and press Enter or type out a apps name followed by a value, e.g 'spotify 20'";
        Icon = new IconInfo("\uE995");
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        RaiseItemsChanged();
    }

    public override IListItem[] GetItems()
    {
        var (parsedVolume, appFilter) = ParseVolumeQuery(SearchText ?? string.Empty);

        var groupedSessions = new Dictionary<string, List<(uint Pid, string SessionId, float VolumePercent)>>(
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

                    list.Add((pid, session.GetSessionInstanceIdentifier, currentPercent));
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
                var (pid, sessionId, volumePercent) = appSessions[n];
                string label = n == 0 ? entry.Key : $"{entry.Key} ({n + 1})";
                string current = $"Current: {(int)Math.Round(volumePercent)}% • PID {pid}";
                var icon = AppIcons.ForProcess((int)pid);

                if (parsedVolume is float volume)
                {
                    // Name and number typed together: set it in one step
                    int targetPercent = (int)Math.Round(volume * 100);

                    items.Add(new ListItem(new SetAppVolumeCommand(entry.Key, volume, sessionId, label))
                    {
                        Title = $"Set {label} volume to {targetPercent}%",
                        Subtitle = current,
                        Icon = icon,
                    });
                }
                else
                {
                    // No number yet: Enter opens the prompt for this session
                    items.Add(new ListItem(new AppVolumePage(label, icon, v => new SetAppVolumeCommand(entry.Key, v, sessionId, label)))
                    {
                        Title = label,
                        Subtitle = current,
                        Icon = icon,
                    });
                }
            }
        }

        // Overall output device: "system 30", "master 30" or "device 30"
        if ("system volume master device".Contains(appFilter, StringComparison.OrdinalIgnoreCase))
        {
            var deviceIcon = new IconInfo("\uE7F5");
            string current = $"Current: {(int)Math.Round(devicePercent)}% • {deviceName}";

            ListItem row = parsedVolume is float deviceVolume
                ? new ListItem(new SetDeviceVolumeCommand(deviceVolume))
                {
                    Title = $"Set system volume to {(int)Math.Round(deviceVolume * 100)}%",
                }
                : new ListItem(new AppVolumePage("System volume", deviceIcon, v => new SetDeviceVolumeCommand(v)))
                {
                    Title = "System volume",
                };
            row.Subtitle = current;
            row.Icon = deviceIcon;

            // Top of the full list, but below apps when you're searching for one
            items.Insert(string.IsNullOrEmpty(appFilter) ? 0 : items.Count, row);
        }

        return items.ToArray();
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