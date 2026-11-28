using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TweakDeck.Services;

internal sealed record UpdateAsset(long Size, string Sha256);
internal sealed record UpdateRelease(string Version, string Name, UpdateAsset Setup, UpdateAsset Portable);
internal sealed record VerifiedUpdate(UpdateRelease Release, byte[] Manifest)
{
    public string Name => Release.Name;
}

internal static class Updates
{
    private const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEyOe56otWutLy+oxi68GpSOG73Ixb32NaR/04ViRUmNoiNV9Ca1/YSy5IKev8isp1tmBJTAFgQC1Y9fCwuHg4wQ==";
    internal const int ManifestLimit = 16 * 1024;
    internal const long AssetLimit = 512 * 1024 * 1024;
    private static readonly Uri Feed = new("https://api.nofears.hu/tweakdeck-updates/");
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        MaxResponseContentBufferSize = ManifestLimit,
        Timeout = Timeout.InfiniteTimeSpan,
    };
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static bool IsInstalled(string executable)
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\TweakDeck");
        return key?.GetValue("InstallPath") is string location &&
               string.Equals(Path.TrimEndingDirectorySeparator(location),
                   Path.GetDirectoryName(executable), StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<VerifiedUpdate> CheckAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var envelope = await Client.GetByteArrayAsync(new Uri(Feed, "latest.json"), timeout.Token)
            .ConfigureAwait(false);
        var release = ReadManifest(envelope);
        var current = typeof(Updates).Assembly.GetName().Version;
        return Version.Parse(release.Version) > current ? new(release, envelope) : null;
    }

    internal static UpdateRelease ReadManifest(byte[] envelope)
    {
        using var document = JsonDocument.Parse(envelope);
        byte[] payload = document.RootElement.GetProperty("payload").GetBytesFromBase64();
        byte[] signature = document.RootElement.GetProperty("signature").GetBytesFromBase64();
        using var signer = ECDsa.Create();
        signer.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey), out _);
        if (!signer.VerifyData(payload, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("The update signature is invalid.");

        var release = JsonSerializer.Deserialize<UpdateRelease>(payload, Json);
        if (release == null || !Version.TryParse(release.Version, out var version) || version.Revision < 0 ||
            version.ToString() != release.Version || string.IsNullOrWhiteSpace(release.Name) ||
            release.Name.Length > 64 || !IsValidAsset(release.Setup) || !IsValidAsset(release.Portable))
            throw new InvalidDataException("The signed update details are invalid.");

        return release;
    }

    private static bool IsValidAsset(UpdateAsset asset) =>
        asset != null && asset.Size is > 0 and <= AssetLimit && asset.Sha256 != null &&
        Regex.IsMatch(asset.Sha256, @"\A[0-9a-fA-F]{64}\z");

    public static async Task DownloadAndStartAsync(VerifiedUpdate update)
    {
        string executable = Environment.ProcessPath;
        bool installed = IsInstalled(executable);
        var release = update.Release;
        string filename = installed ? $"TweakDeck-Setup-{release.Version}.exe" : $"TweakDeck-Portable-{release.Version}.zip";
        var asset = installed ? release.Setup : release.Portable;
        string id = Guid.NewGuid().ToString("N");
        string folder = UpdateProcess.Folder(id);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, installed ? "package.exe" : "package.zip");
        bool opened = false;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            using (var response = await Client.GetAsync(new Uri(Feed, filename), HttpCompletionOption.ResponseHeadersRead,
                       timeout.Token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength is long size && size != asset.Size)
                    throw new InvalidDataException("The download size does not match the signed update.");

                await using var source = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
                await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 81920, useAsync: true);
                await CopyDownloadAsync(source, target, asset.Size, timeout.Token).ConfigureAwait(false);
            }

            await using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 81920, useAsync: true);
            byte[] hash = await SHA256.HashDataAsync(locked, timeout.Token).ConfigureAwait(false);
            if (locked.Length != asset.Size || !CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(asset.Sha256)))
                throw new InvalidDataException("The download checksum does not match the signed update.");

            await File.WriteAllBytesAsync(Path.Combine(folder, "manifest.json"), update.Manifest, timeout.Token)
                .ConfigureAwait(false);
            await Task.Run(() => UpdateProcess.Start(executable, id)).ConfigureAwait(false);
            opened = true;
        }
        finally
        {
            if (!opened)
            {
                UpdateProcess.Clean(id);
            }
        }
    }

    private static async Task CopyDownloadAsync(Stream source, Stream target, long limit, CancellationToken token)
    {
        byte[] buffer = new byte[81920];
        long received = 0;
        int count;
        while ((count = await source.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
        {
            received += count;
            if (received > limit)
                throw new InvalidDataException("The download exceeds the signed size.");
            await target.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
        }
        if (received != limit)
            throw new EndOfStreamException("The update download ended before the signed size was reached.");
    }
}
