using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace NZN.ClipJoin.Infrastructure;

public sealed record FfmpegTools(string FfmpegPath, string FfprobePath)
{
    public static FfmpegTools? Find(string? configuredDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(configuredDirectory))
        {
            return InDirectory(configuredDirectory);
        }

        var directories = new List<string> { Path.Combine(AppContext.BaseDirectory, "tools"), AppContext.BaseDirectory };
        directories.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return directories.Select(InDirectory).FirstOrDefault(tools => tools is not null);
    }

    public static FfmpegTools? InDirectory(string directory)
    {
        string suffix = OperatingSystem.IsWindows() ? ".exe" : "";
        string ffmpeg = Path.Combine(directory, "ffmpeg" + suffix);
        string ffprobe = Path.Combine(directory, "ffprobe" + suffix);
        return File.Exists(ffmpeg) && File.Exists(ffprobe)
            ? new FfmpegTools(Path.GetFullPath(ffmpeg), Path.GetFullPath(ffprobe))
            : null;
    }
}

internal static class MediaProcess
{
    public static Task<string> RunAsync(string executable, IEnumerable<string> args,
        CancellationToken cancellationToken, Action<string>? onLine = null, bool strictErrors = false)
        => CaptureAsync<string>(executable, args, cancellationToken,
            onLine is null ? static reader => reader.ReadToEndAsync() : reader => ReadProgressAsync(reader, onLine),
            strictErrors);

    public static Task<byte[]> ReadBytesAsync(string executable, IEnumerable<string> args, CancellationToken cancellationToken)
        => CaptureAsync<byte[]>(executable, args, cancellationToken, async reader =>
        {
            using var buffer = new MemoryStream();
            await reader.BaseStream.CopyToAsync(buffer).ConfigureAwait(false);
            return buffer.ToArray();
        }, strictErrors: true);

    private static async Task<T> CaptureAsync<T>(string executable, IEnumerable<string> args,
        CancellationToken cancellationToken, Func<StreamReader, Task<T>> readOutput, bool strictErrors)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (string argument in args)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception e)
        {
            throw new IOException($"Could not start {Path.GetFileName(executable)}. {e.Message}", e);
        }

        using CancellationTokenRegistration registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException) { }
            catch (Win32Exception) { }
        });

        Task<string> stderr = ReadErrorTailAsync(process.StandardError);
        Task<T> stdout = readOutput(process.StandardOutput);
        await Task.WhenAll(process.WaitForExitAsync(), stdout, stderr).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        string errors = await stderr.ConfigureAwait(false);
        if (process.ExitCode != 0 || (strictErrors && errors.Length > 0))
        {
            throw new IOException($"{Path.GetFileName(executable)} reported a media error (exit {process.ExitCode}).\n{errors}");
        }

        return await stdout.ConfigureAwait(false);
    }

    private static async Task<string> ReadProgressAsync(StreamReader reader, Action<string> onLine)
    {
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            onLine(line);
        }

        return "";
    }

    private static async Task<string> ReadErrorTailAsync(StreamReader reader)
    {
        const int limit = 6000;
        var tail = new StringBuilder();
        var buffer = new char[2048];
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) != 0)
        {
            tail.Append(buffer, 0, count);
            if (tail.Length > limit)
            {
                tail.Remove(0, tail.Length - limit);
            }
        }

        return tail.ToString().Trim();
    }
}
