using System.Diagnostics;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace AppVolumeControlExtension;

internal static class AppIcons
{
    private static readonly IconInfo Fallback = new("\uE995");

    public static IconInfo ForProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            string? path = process.MainModule?.FileName;

            // "path,0" means: the first icon embedded in that exe
            return string.IsNullOrEmpty(path) ? Fallback : new IconInfo($"{path},0");
        }
        catch
        {
            // Process exited, or Windows won't let us read its path
            return Fallback;
        }
    }
}