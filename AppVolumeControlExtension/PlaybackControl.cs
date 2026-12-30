using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

internal enum PlaybackAction { Play, Pause, Next, Previous }

// Sends a media command to one app's own window
internal sealed partial class PlaybackCommand : InvokableCommand
{
    private const uint WM_APPCOMMAND = 0x0319;
    private const int NextTrack = 11;
    private const int PreviousTrack = 12;
    private const int PlayPause = 14;

    private readonly string _appName;
    private readonly PlaybackAction _action;
    private readonly bool _audible;
    private readonly Action _refresh;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam,
        uint flags, uint timeout, out IntPtr result);

    public PlaybackCommand(string appName, PlaybackAction action, bool audible, Action refresh)
    {
        _appName = appName;
        _action = action;
        _audible = audible;
        _refresh = refresh;
        Name = $"{action} {appName}";
        Icon = new IconInfo(action switch
        {
            PlaybackAction.Play => "\uE768",
            PlaybackAction.Pause => "\uE769",
            PlaybackAction.Next => "\uE893",
            _ => "\uE892",
        });
    }

    public override ICommandResult Invoke()
    {
        // Most apps only understand the play/pause toggle, so skip it if already in that state
        if ((_action == PlaybackAction.Play && _audible) || (_action == PlaybackAction.Pause && !_audible))
        {
            return CommandResult.KeepOpen();
        }

        int command = _action switch
        {
            PlaybackAction.Next => NextTrack,
            PlaybackAction.Previous => PreviousTrack,
            _ => PlayPause,
        };

        // The process making the sound often has no window, so check all with the same name
        var window = Process.GetProcessesByName(_appName)
            .Select(p => p.MainWindowHandle)
            .FirstOrDefault(h => h != IntPtr.Zero);

        if (window == IntPtr.Zero)
        {
            return CommandResult.ShowToast($"{_appName} has no open window to control.");
        }

        SendMessageTimeout(window, WM_APPCOMMAND, window, (IntPtr)(command << 16), 0x0002, 500, out _);

        System.Threading.Thread.Sleep(300);
        _refresh();
        return CommandResult.KeepOpen();
    }
}