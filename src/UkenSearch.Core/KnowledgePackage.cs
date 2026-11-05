using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UkenSearch.Core;

public sealed record KnowledgeManifest(int FormatVersion, string ModelSha256, string EncoderProfile,
    int Dimensions, string SnapshotDate, string CorpusSha256, string VectorsSha256,
    List<SourceFragment> Documents);

// A transport-independent file: bundled today, downloadable from a server later.
// Layout: UKENKB01 + little-endian int32 JSON length + UTF-8 manifest + float32 vectors.
public sealed record KnowledgePackage(KnowledgeManifest Manifest, float[][] Vectors)
{
    public const string FileName = "knowledge.uken";
    private static ReadOnlySpan<byte> Magic => "UKENKB01"u8;
    private const int MaxManifestBytes = 4 * 1024 * 1024;
    public const int MaxDocuments = 20_000;
    public IReadOnlyList<SourceFragment> Documents => Manifest.Documents;

    public static KnowledgePackage LoadBundled()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("UkenSearch.Core.Data.knowledge.uken")
            ?? throw new InvalidDataException("Brak gotowej bazy. Na PC uruchom build.ps1 -Target Prepare, a następnie zbuduj aplikację.");
        return Load(stream);
    }

    public static KnowledgePackage Load(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        stream.ReadExactly(header);
        if (!header[..8].SequenceEqual(Magic)) throw new InvalidDataException("Nieznany format bazy.");
        int manifestLength = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        if (manifestLength <= 0 || manifestLength > MaxManifestBytes) throw new InvalidDataException("Nieprawidłowy rozmiar metadanych.");
        var json = new byte[manifestLength];
        stream.ReadExactly(json);
        var manifest = JsonSerializer.Deserialize(json, KnowledgeJsonContext.Default.KnowledgeManifest)
            ?? throw new InvalidDataException("Brak metadanych bazy.");
        ValidateManifest(manifest);
        int count = manifest.Documents.Count;
        var bytes = new byte[checked(count * EncoderSettings.Dimension * sizeof(float))];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new InvalidDataException("Nadmiarowe dane w bazie.");
        if (Hash(bytes) != manifest.VectorsSha256) throw new InvalidDataException("Uszkodzone wektory (SHA256).");
        var vectors = new float[count][];
        for (int i = 0; i < count; i++)
        {
            vectors[i] = new float[EncoderSettings.Dimension];
            for (int j = 0; j < vectors[i].Length; j++)
                vectors[i][j] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan((i * EncoderSettings.Dimension + j) * sizeof(float), sizeof(float)));
            EncoderSettings.CheckVector(vectors[i]);
        }
        return new KnowledgePackage(manifest, vectors);
    }

    public static void Write(Stream stream, IReadOnlyList<SourceFragment> documents, float[][] vectors, string snapshotDate)
    {
        Corpus.Validate(documents);
        if (documents.Count > MaxDocuments || vectors.Length != documents.Count)
            throw new InvalidDataException("Liczba dokumentów nie odpowiada wektorom albo przekracza limit.");
        var bytes = new byte[checked(vectors.Length * EncoderSettings.Dimension * sizeof(float))];
        for (int i = 0; i < vectors.Length; i++)
        {
            EncoderSettings.CheckVector(vectors[i]);
            for (int j = 0; j < vectors[i].Length; j++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan((i * EncoderSettings.Dimension + j) * sizeof(float), sizeof(float)), vectors[i][j]);
        }
        var manifest = new KnowledgeManifest(1, ModelFile.Sha256, EncoderSettings.Profile, EncoderSettings.Dimension,
            snapshotDate, Corpus.Fingerprint(documents), Hash(bytes), documents.ToList());
        ValidateManifest(manifest);
        var json = JsonSerializer.SerializeToUtf8Bytes(manifest, KnowledgeJsonContext.Default.KnowledgeManifest);
        if (json.Length > MaxManifestBytes) throw new InvalidDataException("Za duże metadane bazy.");
        Span<byte> header = stackalloc byte[12];
        Magic.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], json.Length);
        stream.Write(header);
        stream.Write(json);
        stream.Write(bytes);
    }

    private static void ValidateManifest(KnowledgeManifest manifest)
    {
        if (manifest.FormatVersion != 1 || manifest.ModelSha256 != ModelFile.Sha256 ||
            manifest.EncoderProfile != EncoderSettings.Profile || manifest.Dimensions != EncoderSettings.Dimension)
            throw new InvalidDataException("Baza wymaga innej wersji modelu lub formatu. Zaktualizuj aplikację/bazę.");
        if (manifest.Documents is null || manifest.Documents.Count > MaxDocuments)
            throw new InvalidDataException("Nieprawidłowa liczba materiałów.");
        Corpus.Validate(manifest.Documents);
        if (manifest.CorpusSha256 != Corpus.Fingerprint(manifest.Documents))
            throw new InvalidDataException("Uszkodzone teksty bazy (SHA256).");
        if (!DateOnly.TryParseExact(manifest.SnapshotDate, "yyyy-MM-dd", out _))
            throw new InvalidDataException("Nieprawidłowa data materiałów.");
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

[JsonSerializable(typeof(KnowledgeManifest))]
internal partial class KnowledgeJsonContext : JsonSerializerContext;
