using System.Diagnostics;
using System.Security.Cryptography;
using UkenSearch.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;
string Option(string name, string fallback)
{
    int i = Array.IndexOf(args, name);
    if (i == -1) return fallback;
    if (i + 1 >= args.Length || args[i + 1].StartsWith("--")) throw new ArgumentException("Brak wartości " + name);
    return args[i + 1];
}
var sourcePath = Path.GetFullPath(Option("--corpus", "src/UkenSearch.Core/Data/corpus.json"));
var outputPath = Path.GetFullPath(Option("--output", "src/UkenSearch.Core/Data/knowledge.uken"));
var modelPath = Path.GetFullPath(Option("--model", ".tools/models/" + ModelFile.Name));
var snapshotDate = Option("--snapshot", Corpus.SnapshotDate);
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
var ct = cancellation.Token;
IReadOnlyList<SourceFragment> documents;
using (var input = File.OpenRead(sourcePath)) documents = Corpus.Load(input);
if (documents.Count > KnowledgePackage.MaxDocuments) throw new InvalidDataException("Za dużo materiałów w pakiecie.");

if (!args.Contains("--force") && File.Exists(outputPath))
{
    try
    {
        using var currentFile = File.OpenRead(outputPath);
        var current = KnowledgePackage.Load(currentFile);
        if (current.Manifest.CorpusSha256 == Corpus.Fingerprint(documents) && current.Manifest.SnapshotDate == snapshotDate)
        {
            Console.WriteLine($"Baza aktualna: {documents.Count} fragmentów. Pominięto obliczanie wektorów.");
            return;
        }
    }
    catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException or System.Text.Json.JsonException)
    {
        Console.WriteLine("Odtwarzanie niezgodnej/uszkodzonej bazy: " + ex.Message);
    }
}

var watch = Stopwatch.StartNew();
await ModelFile.EnsureAsync(modelPath, new ConsoleProgress(), ct);
using var encoder = await EncoderSettings.LoadAsync(modelPath);
var vectors = new float[documents.Count][];
for (int i = 0; i < documents.Count; i++)
{
    ct.ThrowIfCancellationRequested();
    Console.WriteLine($"Przygotowanie na PC: {i + 1}/{documents.Count} — {documents[i].Id}");
    vectors[i] = (await encoder.EncodeDocumentsAsync([documents[i].Text], [documents[i].Title], ct))[0];
    EncoderSettings.CheckVector(vectors[i]);
}
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
var partial = outputPath + ".part";
try
{
    using (var output = File.Create(partial)) KnowledgePackage.Write(output, documents, vectors, snapshotDate);
    using (var input = File.OpenRead(partial))
    {
        var saved = KnowledgePackage.Load(input);
        if (saved.Manifest.CorpusSha256 != Corpus.Fingerprint(documents) ||
            saved.Vectors.Where((v, i) => !v.SequenceEqual(vectors[i])).Any())
            throw new InvalidDataException("Weryfikacja zapisanego pakietu nie powiodła się.");
    }
    ct.ThrowIfCancellationRequested();
    File.Move(partial, outputPath, overwrite: true);
}
finally { if (File.Exists(partial)) File.Delete(partial); }
using var verifiedFile = File.OpenRead(outputPath);
Console.WriteLine($"Gotowe: {outputPath}\n{verifiedFile.Length} bajtów; {documents.Count} wektorów po {EncoderSettings.Dimension} float32; {watch.Elapsed.TotalSeconds:F1} s.");
Console.WriteLine("SHA256: " + Convert.ToHexString(SHA256.HashData(verifiedFile)).ToLowerInvariant());

sealed class ConsoleProgress : IProgress<string> { public void Report(string value) => Console.WriteLine(value); }
