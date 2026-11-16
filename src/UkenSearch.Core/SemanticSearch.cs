using System.Diagnostics;
using SentenceTransformers.EmbeddingGemma2;

namespace UkenSearch.Core;

public sealed class SemanticSearch : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SentenceEncoder? _encoder;
    private float[][]? _vectors;
    public IReadOnlyList<SourceFragment> Documents { get; private set; } = [];
    public string? SnapshotDate { get; private set; }
    public bool IsReady => _encoder is not null && _vectors is not null;

    public async Task InitializeAsync(string modelPath, IProgress<string>? progress, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (IsReady) return;
            ct.ThrowIfCancellationRequested();
            progress?.Report("Wczytywanie gotowej bazy z pakietu aplikacji…");
            var package = KnowledgePackage.LoadBundled();
            await ModelFile.EnsureAsync(modelPath, progress, ct);
            progress?.Report("Ładowanie EmbeddingGemma 2 na CPU…");
            var encoder = await EncoderSettings.LoadAsync(modelPath);
            try
            {
                ct.ThrowIfCancellationRequested();
                _vectors = package.Vectors;
                Documents = package.Documents;
                SnapshotDate = package.Manifest.SnapshotDate;
                _encoder = encoder;
            }
            catch { encoder.Dispose(); throw; }
        }
        finally { _gate.Release(); }
    }

    public async Task<SearchResponse> SearchAsync(string query, CancellationToken ct, int maxResults = 3)
    {
        if (string.IsNullOrWhiteSpace(query)) throw new ArgumentException("Wpisz pytanie.");
        if (query.Length > 500) throw new ArgumentException("Pytanie może mieć najwyżej 500 znaków.");
        if (maxResults <= 0) throw new ArgumentOutOfRangeException(nameof(maxResults));
        await _gate.WaitAsync(ct);
        try
        {
            if (!IsReady) throw new InvalidOperationException("Najpierw uruchom model.");
            var watch = Stopwatch.StartNew();
            var vector = (await _encoder!.EncodeQueriesAsync([query.Trim()], cancellationToken: ct))[0];
            EncoderSettings.CheckVector(vector);
            var hits = Documents.Select((doc, i) => new SearchHit(doc, Cosine(vector, _vectors![i])))
                .OrderByDescending(x => x.Similarity).ThenBy(x => x.Fragment.Id).Take(maxResults).ToArray();
            return new SearchResponse(hits, watch.Elapsed);
        }
        finally { _gate.Release(); }
    }

    public static float Cosine(float[] a, float[] b)
    {
        if (a.Length != b.Length || a.Length == 0) throw new ArgumentException("Niezgodne rozmiary wektorów.");
        double dot = 0, aa = 0, bb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (!float.IsFinite(a[i]) || !float.IsFinite(b[i])) throw new ArgumentException("Nieprawidłowy wektor.");
            dot += (double)a[i] * b[i]; aa += (double)a[i] * a[i]; bb += (double)b[i] * b[i];
        }
        if (aa == 0 || bb == 0) throw new ArgumentException("Zerowy wektor.");
        return (float)Math.Clamp(dot / Math.Sqrt(aa * bb), -1, 1);
    }

    public void Dispose() { _encoder?.Dispose(); _gate.Dispose(); }
}
