using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace TweakDeck.Services;

internal static class UpdateProcess
{
    private const string Prefix = "TweakDeck-apply-";
    private const string Helper = "TweakDeck-Updater.exe";

    // TweakDeck runs elevated. Keep the helper and the packages outside user-writable temp folders.
    internal static string Folder(string id) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Prefix + id);

    private static string ReadyEvent(string id) => @"Local\" + Prefix + id;

    private static Process Launch(string executable, params string[] arguments)
    {
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Environment.SystemDirectory,
        };
        foreach (string argument in arguments)
            info.ArgumentList.Add(argument);
        return Process.Start(info) ?? throw new InvalidOperationException("Windows could not start the update process.");
    }

    internal static void Start(string executable, string id)
    {
        string helper = Path.Combine(Folder(id), Helper);
        File.Copy(executable, helper);
        using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, ReadyEvent(id));
        using var child = Launch(helper, "--apply-update", Environment.ProcessId.ToString());
        for (int i = 0; i < 100; i++)
        {
            if (ready.WaitOne(100)) return;
            if (child.HasExited) break;
        }

        if (!child.HasExited) child.Kill();
        throw new InvalidOperationException("The update process did not start.");
    }

    internal static int Run(string parentId)
    {
        string folder = Path.GetDirectoryName(Environment.ProcessPath);
        string name = Path.GetFileName(folder);
        if (!name.StartsWith(Prefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(name[Prefix.Length..], "N", out var guid) ||
            !string.Equals(folder, Folder(guid.ToString("N")), StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(parentId, out int pid))
            return 1;

        string id = guid.ToString("N");
        string executable;
        using (var ready = EventWaitHandle.OpenExisting(ReadyEvent(id)))
        using (var parent = Process.GetProcessById(pid))
        {
            executable = parent.MainModule.FileName;
            // Acquire the process handle before letting the original instance close.
            _ = parent.SafeHandle;
            ready.Set();
            if (!parent.WaitForExit(30_000))
                return 1;
        }

        string installId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(executable.ToUpperInvariant())));
        using var gate = new Mutex(false, @"Local\TweakDeck-Update-" + installId);
        try
        {
            if (!gate.WaitOne(0))
            {
                Clean(id);
                return 1;
            }
        }
        catch (AbandonedMutexException)
        {
            // This process now owns the mutex and checks the executable version again below.
        }

        try
        {
            Apply(folder, executable, id);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"TweakDeck could not finish the update.\n\n{ex.Message}",
                "TweakDeck update", MessageBoxButton.OK, MessageBoxImage.Error);
            if (File.Exists(executable))
            {
                using var old = Launch(executable, "--update-failed", id);
            }
            return 1;
        }
        finally
        {
            gate.ReleaseMutex();
        }
    }

    private static void Apply(string folder, string executable, string id)
    {
        string manifest = Path.Combine(folder, "manifest.json");
        using var input = File.OpenRead(manifest);
        if (input.Length is <= 0 or > Updates.ManifestLimit)
            throw new InvalidDataException("The update manifest has an invalid size.");
        byte[] envelope = new byte[(int)input.Length];
        input.ReadExactly(envelope);
        var release = Updates.ReadManifest(envelope);
        var expectedVersion = Version.Parse(release.Version);
        if (expectedVersion <= ReadVersion(executable))
            throw new InvalidOperationException("This update is no longer newer than the installed executable.");

        bool installed = Updates.IsInstalled(executable);
        string path = Path.Combine(folder, installed ? "package.exe" : "package.zip");
        var asset = installed ? release.Setup : release.Portable;
        // Recheck the signed package after switching processes and lock it during use.
        using var package = File.OpenRead(path);
        if (package.Length != asset.Size ||
            !CryptographicOperations.FixedTimeEquals(SHA256.HashData(package), Convert.FromHexString(asset.Sha256)))
            throw new InvalidDataException("The downloaded update did not match its signed checksum.");
        package.Position = 0;

        if (installed)
        {
            using var setup = Launch(path, "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/SP-",
                "/DIR=" + Path.GetDirectoryName(executable));
            setup.WaitForExit();
            if (setup.ExitCode != 0 || ReadVersion(executable) != expectedVersion)
                throw new InvalidOperationException($"Setup did not apply the update (exit code {setup.ExitCode}).");
            using var updated = Launch(executable, "--update-complete", id);
            return;
        }

        ApplyPortable(package, executable, expectedVersion, id);
    }

    private static void ApplyPortable(Stream package, string executable, Version expectedVersion, string id)
    {
        string staged = executable + "." + id + ".new";
        string backup = executable + "." + id + ".bak";
        try
        {
            using var zip = new ZipArchive(package, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count != 1 || zip.Entries[0].FullName != "TweakDeck.exe" ||
                zip.Entries[0].Length is <= 0 or > Updates.AssetLimit)
                throw new InvalidDataException("The portable ZIP does not contain the expected executable.");
            using (var source = zip.Entries[0].Open())
            using (var target = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                source.CopyTo(target);
            if (ReadVersion(staged) != expectedVersion)
                throw new InvalidDataException("The portable executable version does not match the manifest.");

            File.Replace(staged, executable, backup);
            try
            {
                using var updated = Launch(executable, "--update-complete", id);
            }
            catch
            {
                File.Replace(backup, executable, null);
                throw;
            }
            TryDelete(backup);
        }
        finally
        {
            TryDelete(staged);
        }
    }

    private static Version ReadVersion(string executable)
    {
        var info = FileVersionInfo.GetVersionInfo(executable);
        return new(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
    }

    internal static void Clean(string id)
    {
        if (!Guid.TryParseExact(id, "N", out var guid)) return;
        string folder = Folder(guid.ToString("N"));
        foreach (string file in new[] { Helper, "manifest.json", "package.exe", "package.zip" })
            TryDelete(Path.Combine(folder, file));
        try { Directory.Delete(folder); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal static async Task CleanAfterRelaunchAsync(string id)
    {
        for (int i = 0; i < 10; i++)
        {
            Clean(id);
            if (!Guid.TryParseExact(id, "N", out var guid) || !Directory.Exists(Folder(guid.ToString("N"))))
                return;
            await Task.Delay(400).ConfigureAwait(false);
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
