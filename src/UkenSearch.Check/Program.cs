using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Buffers.Binary;
using UkenSearch.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var modelPath = args.FirstOrDefault(x => !x.StartsWith("--"))
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UkenSearch", "models", ModelFile.Name);
if (args.Contains("--unit"))
{
    void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    Check(Math.Abs(SemanticSearch.Cosine([2, 0], [5, 0]) - 1) < 0.0001, "normalization");
    Check(Math.Abs(SemanticSearch.Cosine([1, 0], [0, 1])) < 0.0001, "orthogonal");
    Check(SemanticSearch.Cosine([1, 0], [-1, 0]) < -0.99, "opposite");
    bool rejected = false;
    try { SemanticSearch.Cosine([0, 0], [1, 0]); } catch (ArgumentException) { rejected = true; }
    Check(rejected, "zero vector rejected");
    Check(Corpus.Load().Count == 12, "12 real source summaries");
    using var s = new SemanticSearch();
    rejected = false;
    try { await s.SearchAsync(" ", default); } catch (ArgumentException) { rejected = true; }
    Check(rejected, "empty query rejected");
    var temp = Path.Combine(Path.GetTempPath(), "uken-test-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(temp);
    var file = Path.Combine(temp, ModelFile.Name);
    await File.WriteAllTextAsync(file, "existing file");
    rejected = false;
    try { await ModelFile.InstallAsync(new MemoryStream([1, 2, 3]), file, null, default); }
    catch (InvalidDataException) { rejected = true; }
    Check(rejected && await File.ReadAllTextAsync(file) == "existing file" && !File.Exists(file + ".part"), "invalid import preserves existing file");
    File.Delete(file); Directory.Delete(temp);

    bool RejectPackage(byte[] bytes)
    {
        try { KnowledgePackage.Load(new MemoryStream(bytes)); return false; }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException or JsonException) { return true; }
    }
    byte[] ChangeManifest(byte[] bytes, Action<JsonObject> change)
    {
        int length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8, 4));
        var manifest = JsonNode.Parse(bytes.AsSpan(12, length))!.AsObject();
        change(manifest);
        var json = JsonSerializer.SerializeToUtf8Bytes(manifest);
        var changed = new byte[12 + json.Length + bytes.Length - 12 - length];
        bytes.AsSpan(0, 8).CopyTo(changed);
        BinaryPrimitives.WriteInt32LittleEndian(changed.AsSpan(8, 4), json.Length);
        json.CopyTo(changed, 12);
        bytes.AsSpan(12 + length).CopyTo(changed.AsSpan(12 + json.Length));
        return changed;
    }
    var documents = Corpus.Load();
    var library = UkenSearch.App.MaterialCatalog.CreateLibrary();
    Check(library.Count == documents.Count && library.Select(x => x.Number).Distinct().Count() == documents.Count &&
        library.Zip(documents).All(x => x.First.Id == x.Second.Id && x.First.Title == x.Second.Title &&
            x.First.Text == x.Second.Text && x.First.SourceUrl == x.Second.SourceUrl),
        "UI catalog preserves every corpus field and assigns distinct numbers");
    Check(library.All(x => x.VerifiedOn?.ToString("yyyy-MM-dd") == Corpus.SnapshotDate &&
        !string.IsNullOrWhiteSpace(x.Category) && x.HasSource && !x.HasSimilarity),
        "catalog dates match snapshot and unsearched rows have no similarity");
    var hitMaterial = UkenSearch.App.MaterialCatalog.FromFragment(documents[9], 0.83f);
    Check(hitMaterial.Id == "sekretariat" && hitMaterial.Number == 10 && hitMaterial.Similarity == 0.83f &&
        hitMaterial.HasSimilarity && !library[9].HasSimilarity,
        "ranked result keeps identity and score without contaminating catalog");
    var demo = UkenSearch.App.MaterialCatalog.CreateExample(13);
    Check(demo.Id != UkenSearch.App.MaterialCatalog.CreateExample(14).Id && !demo.HasSource &&
        demo.VerifiedOn is null && !demo.HasSimilarity && !documents.Any(x => x.Id == demo.Id),
        "local examples have unique IDs and no fabricated source date or embedding");
    var vectors = documents.Select((_, i) => Enumerable.Range(0, EncoderSettings.Dimension)
        .Select(j => j == i ? 1f : 0f).ToArray()).ToArray();
    using var encoded = new MemoryStream();
    KnowledgePackage.Write(encoded, documents, vectors, Corpus.SnapshotDate);
    var bytes = encoded.ToArray();
    var restored = KnowledgePackage.Load(new MemoryStream(bytes));
    Check(restored.Documents.SequenceEqual(documents) && restored.Vectors.Where((v, i) => !v.SequenceEqual(vectors[i])).Count() == 0,
        "package preserves document order and exact float32 vectors");
    Check(RejectPackage(ChangeManifest(bytes, x => x["ModelSha256"] = new string('0', 64))), "incompatible model rejected");
    Check(RejectPackage(ChangeManifest(bytes, x => x["Dimensions"] = 128)), "incompatible dimensions rejected");
    Check(RejectPackage(ChangeManifest(bytes, x => x["Documents"]![0]!["Text"] = "Changed text")), "changed text without matching fingerprint rejected");
    var damaged = (byte[])bytes.Clone(); damaged[^1] ^= 1;
    Check(RejectPackage(damaged), "corrupt vectors rejected");
    Check(RejectPackage(bytes[..^1]), "truncated package rejected");
    var bundled = KnowledgePackage.LoadBundled();
    Check(bundled.Manifest.CorpusSha256 == Corpus.Fingerprint(documents) && bundled.Vectors.Length == documents.Count,
        "bundled real index matches current source corpus");
    await DatabaseChecks.RunAsync(Check);
    await FormChecks.RunAsync(Check);
    return;
}
if (args.Contains("--offline") && !await ModelFile.IsValidAsync(modelPath))
    throw new InvalidOperationException("Offline check requires an already downloaded and verified model.");
using var search = new SemanticSearch();
var watch = Stopwatch.StartNew();
await search.InitializeAsync(modelPath, new ConsoleProgress(), default);
Console.WriteLine($"Ready in {watch.Elapsed.TotalSeconds:F1}s. Loaded {search.Documents.Count} PRECOMPUTED document vectors; device computes queries only. Real model: {ModelFile.Name}");
var checks = new (string Query, string Expected)[]
{
    ("Nie mogę zapłacić całego czesnego od razu. Czy mogę podzielić płatność?", "raty"),
    ("Chcę studiować przez semestr za granicą", "erasmus"),
    ("Potrzebuję dokumentu studenckiego na smartfonie", "legitymacja"),
    ("Gdzie jest biuro Instytutu Nauk Technicznych i jaki ma telefon?", "sekretariat"),
    ("Skąd pobrać wzór pracy licencjackiej?", "dyplom"),
    ("Na jaki adres napisać w sprawie faktury?", "finanse")
};
var report = new List<object>();
int correct = 0;
foreach (var check in checks)
{
    var response = await search.SearchAsync(check.Query, default);
    bool ok = response.Hits[0].Fragment.Id == check.Expected;
    if (ok) correct++;
    Console.WriteLine($"{(ok ? "PASS" : "MISS")} {check.Query} -> {response.Hits[0].Fragment.Id}, {response.Elapsed.TotalMilliseconds:F0}ms");
    report.Add(new { check.Query, check.Expected, Top1Correct = ok, Milliseconds = response.Elapsed.TotalMilliseconds,
        Results = response.Hits.Select(x => new { x.Fragment.Id, x.Similarity }) });
}
Console.WriteLine($"Top1 {correct}/{checks.Length}");
Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
// Quality is measured separately from successful model execution.
if (args.Contains("--strict-quality") && correct != checks.Length) Environment.ExitCode = 2;

sealed class ConsoleProgress : IProgress<string> { public void Report(string value) => Console.WriteLine(value); }
