using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using Microsoft.Win32;

namespace NZN.ClipJoin.App;

internal static class UpdateRunner
{
    private const string AppFile = "NZN-ClipJoin.exe";
    private const string HelperFile = "UpdateHelper.exe";
    private const string WorkPrefix = "nzn-clipjoin-update-";
    private const string CleanupVariable = "NZN_CLIPJOIN_UPDATE_WORK";
    internal static Version CurrentVersion { get; } = ReadVersion(typeof(UpdateRunner).Assembly.GetName().Version!);

    private static Version ReadVersion(Version version) => new(version.Major, version.Minor, version.Build);

#pragma warning disable IL3000 // An empty assembly location identifies the published single-file app.
    internal static bool CanApply => RuntimeInformation.ProcessArchitecture == Architecture.X64
        && string.IsNullOrEmpty(typeof(UpdateRunner).Assembly.Location);
#pragma warning restore IL3000

    internal static bool IsInstalled
    {
        get
        {
            using var registry = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            using var key = registry.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\NZN-ClipJoin");
            string directory = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            return key?.GetValue("InstallLocation") is string location
                && string.Equals(Path.TrimEndingDirectorySeparator(location), directory, StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(directory, "Uninstall.exe"));
        }
    }

    internal static async Task StartHelperAsync(string work, string package, bool installed, Version version,
        string sha256, CancellationToken token)
    {
        string executable = Environment.ProcessPath!;
        string helper = Path.Combine(work, HelperFile);
        File.Copy(executable, helper);
        using var parent = Process.GetCurrentProcess();
        string signal = $@"Local\NZN-ClipJoin-Helper-{Guid.NewGuid():N}";
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, signal);
        using var process = Start(helper, work,
            ["--apply-update", parent.Id.ToString(), parent.StartTime.ToUniversalTime().Ticks.ToString(),
                executable, Path.GetFileName(package), installed ? "installer" : "portable", version.ToString(), sha256, signal]);
        bool started = false;
        try
        {
            var timeout = Stopwatch.StartNew();
            while (!process.HasExited && timeout.Elapsed < TimeSpan.FromSeconds(15))
            {
                token.ThrowIfCancellationRequested();
                if (ready.WaitOne(0))
                {
                    started = true;
                    return;
                }
                await Task.Delay(100, token);
            }
            throw new IOException("The updater could not start or obtain write access to the app folder.");
        }
        finally
        {
            if (!started)
                StopProcess(process);
        }
    }

    internal static string CreateWorkDirectory() => Directory.CreateTempSubdirectory(WorkPrefix).FullName;

    internal static bool TryRun(string[] args)
    {
        if (args is not ["--apply-update", var pid, var created, var executable, var asset, var mode, var version, var digest, var signal])
            return false;

        string work = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        if (!IsWorkDirectory(work) || Path.GetFileName(Environment.ProcessPath) != HelperFile
            || asset != Path.GetFileName(asset) || !Path.IsPathFullyQualified(executable))
            return true;

        string directory = Path.GetDirectoryName(executable)!;
        string package = Path.Combine(work, asset);
        bool restartOnError = false;
        bool installer = mode == "installer";
        Environment.SetEnvironmentVariable(CleanupVariable, work);
        try
        {
            using var updateLock = new FileStream(Path.Combine(directory, ".nzn-update.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            SignalReady(signal);
            WaitForParent(int.Parse(pid), long.Parse(created));
            restartOnError = true;
            // Keep the verified file open against writes during extraction or installer execution.
            using var verified = File.OpenRead(package);
            if (!Convert.ToHexString(SHA256.HashData(verified)).Equals(digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The update failed SHA-256 verification.");
            verified.Position = 0;

            if (installer)
            {
                EnsureVersion(package, version);
                var start = new ProcessStartInfo(package)
                {
                    UseShellExecute = false,
                    WorkingDirectory = work,
                    // NSIS requires /D last and unquoted, including paths with spaces.
                    Arguments = $"/S /D={directory}"
                };
                using var setup = Process.Start(start) ?? throw new IOException("Setup could not start.");
                setup.WaitForExit();
                if (setup.ExitCode != 0)
                    throw new IOException($"Setup failed with exit code {setup.ExitCode}.");

                EnsureVersion(executable, version);
                using var restarted = Start(executable, directory, []);
            }
            else
            {
                ApplyPortable(verified, executable, version);
            }
        }
        catch (Exception error)
        {
            if (restartOnError)
                MessageBox.Show($"อัปเดตไม่สำเร็จ\n\n{error.Message}", "NZN-ClipJoin", MessageBoxButton.OK, MessageBoxImage.Error);
            if (restartOnError && error is not RollbackException)
            {
                try { using var restarted = Start(executable, directory, []); }
                catch (Exception restartError)
                {
                    MessageBox.Show(restartError.Message, "NZN-ClipJoin", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        finally
        {
            TryDeleteFile(package);
        }
        return true;
    }

    private static void WaitForParent(int pid, long created)
    {
        Process parent;
        try { parent = Process.GetProcessById(pid); }
        catch (ArgumentException) { return; }

        using (parent)
        {
            if (!parent.HasExited && parent.StartTime.ToUniversalTime().Ticks == created && !parent.WaitForExit(30000))
                throw new IOException("The current app is still running.");
        }
    }

    private static void ApplyPortable(Stream zip, string executable, string version)
    {
        string directory = Path.GetDirectoryName(executable)!;
        string transaction = Path.Combine(directory, $".nzn-update-{Guid.NewGuid():N}");
        string incoming = Path.Combine(transaction, "incoming");
        string backup = Path.Combine(transaction, "backup");
        var changed = new List<(string Target, string? Backup)>();
        var createdDirectories = new List<string>();
        bool retainBackup = false;
        try
        {
            Directory.CreateDirectory(backup);
            ZipFile.ExtractToDirectory(zip, incoming);
            string bundledApp = Path.Combine(incoming, AppFile);
            EnsureVersion(bundledApp, version);

            var files = Directory.EnumerateFiles(incoming, "*", SearchOption.AllDirectories)
                .Where(file => !file.Equals(bundledApp, StringComparison.OrdinalIgnoreCase))
                .Append(bundledApp);
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                string relative = Path.GetRelativePath(incoming, file);
                string target = file == bundledApp ? executable : Path.Combine(directory, relative);
                if (!targets.Add(target) || relative.StartsWith(".nzn-update", StringComparison.OrdinalIgnoreCase)
                    || relative.Equals("NZN-ClipJoin.settings.json", StringComparison.OrdinalIgnoreCase)
                    || relative.Equals("Uninstall.exe", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Unexpected file in the portable package: {relative}");

                EnsureDirectory(Path.GetDirectoryName(target)!, directory, createdDirectories);
                if (File.Exists(target))
                {
                    RejectReparsePoint(target);
                    string saved = Path.Combine(backup, Path.GetRelativePath(directory, target));
                    Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                    changed.Add((target, saved));
                    File.Replace(file, target, saved);
                }
                else
                {
                    File.Move(file, target);
                    changed.Add((target, null));
                }
            }

            VerifyStartup(executable, directory);
        }
        catch (Exception updateError)
        {
            var restoreErrors = new List<Exception>();
            foreach (var (target, saved) in Enumerable.Reverse(changed))
            {
                try
                {
                    if (saved is null)
                        File.Delete(target);
                    else if (File.Exists(saved))
                        File.Move(saved, target, overwrite: true);
                }
                catch (Exception error) { restoreErrors.Add(error); }
            }
            if (restoreErrors.Count > 0)
            {
                retainBackup = true;
                throw new RollbackException($"กู้คืนไฟล์อัตโนมัติไม่สำเร็จ ไฟล์สำรองอยู่ที่\n{backup}\n\n{restoreErrors[0].Message}", updateError);
            }

            foreach (string path in Enumerable.Reverse(createdDirectories))
            {
                try { Directory.Delete(path); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            throw;
        }
        finally
        {
            if (!retainBackup)
            {
                try { Directory.Delete(transaction, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static void EnsureDirectory(string path, string root, List<string> created)
    {
        if (path.Equals(root, StringComparison.OrdinalIgnoreCase))
            return;
        EnsureDirectory(Path.GetDirectoryName(path)!, root, created);
        if (Directory.Exists(path))
            RejectReparsePoint(path);
        else
        {
            Directory.CreateDirectory(path);
            created.Add(path);
        }
    }

    private static void RejectReparsePoint(string path)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException($"The update cannot overwrite a link: {path}");
    }

    private static void EnsureVersion(string executable, string version)
    {
        var info = FileVersionInfo.GetVersionInfo(executable);
        if ($"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}" != version)
            throw new InvalidDataException($"The package does not contain app version {version}.");
    }

    private static void VerifyStartup(string executable, string directory)
    {
        string signal = $@"Local\NZN-ClipJoin-Update-{Guid.NewGuid():N}";
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, signal);
        using var child = Start(executable, directory, ["--update-ready", signal]);
        var timeout = Stopwatch.StartNew();
        while (!child.HasExited && timeout.Elapsed < TimeSpan.FromSeconds(30))
        {
            if (ready.WaitOne(200) && !child.WaitForExit(2000))
                return;
        }
        StopProcess(child);
        throw new IOException("รุ่นใหม่เปิดไม่สำเร็จ ระบบกู้คืนไฟล์รุ่นเดิมแล้ว");
    }

    private static void StopProcess(Process process)
    {
        if (process.HasExited)
            return;
        try { process.Kill(); }
        catch (InvalidOperationException) when (process.HasExited) { }
        process.WaitForExit();
    }

    internal static void SignalReady(string signal)
    {
        if (EventWaitHandle.TryOpenExisting(signal, out var ready))
        {
            using (ready)
                ready.Set();
        }
    }

    private static Process Start(string executable, string directory, string[] args)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = directory };
        foreach (string argument in args)
            start.ArgumentList.Add(argument);
        return Process.Start(start) ?? throw new IOException($"Could not start {executable}.");
    }

    internal static async Task CleanHelperAsync()
    {
        string? work = Environment.GetEnvironmentVariable(CleanupVariable);
        Environment.SetEnvironmentVariable(CleanupVariable, null);
        if (work is null || !IsWorkDirectory(work))
            return;

        string helper = Path.Combine(work, HelperFile);
        // The replacement can render while the helper still has its executable open.
        for (int attempt = 0; attempt < 15; attempt++)
        {
            await Task.Delay(500);
            TryDeleteFile(helper);
            if (!File.Exists(helper))
            {
                try { Directory.Delete(work); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return;
            }
        }
    }

    private static bool IsWorkDirectory(string path) =>
        Path.GetFileName(path).StartsWith(WorkPrefix, StringComparison.Ordinal)
        && string.Equals(Path.GetDirectoryName(path), Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
            StringComparison.OrdinalIgnoreCase);

    private static void TryDeleteFile(string file)
    {
        try { File.Delete(file); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private sealed class RollbackException(string message, Exception inner) : IOException(message, inner);
}
