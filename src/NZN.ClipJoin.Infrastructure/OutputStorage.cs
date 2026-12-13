using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace NZN.ClipJoin.Infrastructure;

public sealed record DestinationCapacity(long AvailableBytes, string FileSystem);

internal static class OutputStorage
{
    public static DestinationCapacity Inspect(string directory)
    {
        if (!OperatingSystem.IsWindows())
        {
            var drive = new DriveInfo(Path.GetPathRoot(directory)!);
            return new DestinationCapacity(drive.AvailableFreeSpace, drive.DriveFormat);
        }

        var volume = new StringBuilder(32768);
        var format = new StringBuilder(64);
        if (!GetDiskFreeSpaceEx(directory, out long available, out _, out _) ||
            !GetVolumePathName(directory, volume, volume.Capacity) ||
            !GetVolumeInformation(volume.ToString(), IntPtr.Zero, 0, out _, out _, out _, format, format.Capacity))
        {
            throw new IOException($"Could not read free space and file system for {directory}.",
                new Win32Exception(Marshal.GetLastWin32Error()));
        }

        return new DestinationCapacity(available, format.ToString());
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string directory, out long available, out long total, out long free);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumePathName(string path, StringBuilder volume, int length);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformation(string root, IntPtr label, int labelSize, out uint serial,
        out uint componentLength, out uint flags, StringBuilder fileSystem, int fileSystemSize);
}
