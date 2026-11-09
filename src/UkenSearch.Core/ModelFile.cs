using System.Security.Cryptography;

namespace UkenSearch.Core;

public static class ModelFile
{
    public const string Name = "embeddinggemma-2-text-270m.litertlm";
    public const long Size = 164626432;
    public const string Sha256 = "2d079ee2f6f066b1f368e8d7c819f55214eaef1d0513b312321901f30ab286fb";
    public const string Url = "https://huggingface.co/litert-community/embeddinggemma-2-text-270m-litert-lm/resolve/9be6e8b90982095dc05c2bd162e4b954ee4dbac7/embeddinggemma-2-text-270m.litertlm";

    public static async Task<bool> IsValidAsync(string path, CancellationToken ct = default)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != Size) return false;
        await using var stream = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, ct))
            .Equals(Sha256, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task EnsureAsync(string path, IProgress<string>? progress, CancellationToken ct)
    {
        progress?.Report("Sprawdzanie pliku modelu…");
        if (await IsValidAsync(path, ct)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
        using var response = await client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        await InstallAsync(source, path, progress, ct);
    }

    // A partial download never replaces a working model. Cancellation leaves no .part file.
    public static async Task InstallAsync(Stream source, string path, IProgress<string>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var partial = path + ".part";
        try
        {
            await using (var target = File.Create(partial))
            {
                byte[] buffer = new byte[128 * 1024];
                long total = 0;
                int previousPercent = -1;
                int count;
                while ((count = await source.ReadAsync(buffer, ct)) > 0)
                {
                    total += count;
                    if (total > Size) throw new InvalidDataException("Wybrano inny model. Wymagany jest EmbeddingGemma 2 Text 270M.");
                    await target.WriteAsync(buffer.AsMemory(0, count), ct);
                    int percent = (int)(100 * total / Size);
                    if (percent != previousPercent)
                    {
                        progress?.Report($"Zapisywanie modelu: {percent}% ({total / 1_000_000} / 165 MB)");
                        previousPercent = percent;
                    }
                }
            }
            progress?.Report("Weryfikacja SHA256 modelu…");
            if (!await IsValidAsync(partial, ct))
                throw new InvalidDataException("Niepełny lub niezgodny plik modelu. Spróbuj ponownie.");
            File.Move(partial, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(partial)) File.Delete(partial);
        }
    }
}
