using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UkenSearch.Core;

public sealed record SourceFragment(string Id, string Title, string Text, string SourceUrl);
public sealed record SearchHit(SourceFragment Fragment, float Similarity);
public sealed record SearchResponse(IReadOnlyList<SearchHit> Hits, TimeSpan Elapsed);

public static class Corpus
{
    public const string SnapshotDate = "2026-10-25";
    public static IReadOnlyList<SourceFragment> Load()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("UkenSearch.Core.Data.corpus.json")
            ?? throw new InvalidOperationException("Brak zestawu materiałów.");
        return Load(stream);
    }

    public static IReadOnlyList<SourceFragment> Load(Stream stream)
    {
        var data = JsonSerializer.Deserialize(stream, CorpusJsonContext.Default.ListSourceFragment)
            ?? throw new InvalidDataException("Nieprawidłowy zestaw materiałów.");
        Validate(data);
        return data;
    }

    public static void Validate(IReadOnlyList<SourceFragment> data)
    {
        if (data.Count == 0 || data.Any(x => x is null || string.IsNullOrWhiteSpace(x.Id) ||
            string.IsNullOrWhiteSpace(x.Title) || string.IsNullOrWhiteSpace(x.Text) ||
            !Uri.TryCreate(x.SourceUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https") ||
            data.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != data.Count)
            throw new InvalidDataException("Puste dane, nieprawidłowe źródła lub powtórzone identyfikatory.");
    }

    public static string Fingerprint(IReadOnlyList<SourceFragment> data) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(data.ToList(),
            CorpusJsonContext.Default.ListSourceFragment))).ToLowerInvariant();
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(List<SourceFragment>))]
internal partial class CorpusJsonContext : JsonSerializerContext;
