using System.Globalization;
using UkenSearch.Core;
using UkenSearch.App.Models;

namespace UkenSearch.App;

// Numbers belong to this corpus version, never to the result ranking.
// Textual IDs and prepared vectors remain unchanged.
internal static class MaterialCatalog
{
    private static readonly IReadOnlyList<SourceFragment> Materials = Corpus.Load();
    private static readonly Dictionary<string, int> Numbers = Materials
        .Select((material, index) => (material.Id, Number: index + 1))
        .ToDictionary(x => x.Id, x => x.Number, StringComparer.Ordinal);

    public static int NumberFor(string id) => Numbers.TryGetValue(id, out var number)
        ? number : throw new ArgumentException("Materiał nie należy do bieżącej bazy.", nameof(id));

    public static List<Material> CreateLibrary() => Materials.Select(x => FromFragment(x)).ToList();

    public static bool IsIndexed(string id) => Numbers.ContainsKey(id);

    public static Material FromFragment(SourceFragment source, float? similarity = null) => new()
    {
        Number = NumberFor(source.Id), Id = source.Id, Title = source.Title,
        Text = source.Text, SourceUrl = source.SourceUrl,
        VerifiedOn = DateTime.ParseExact(Corpus.SnapshotDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
        Category = source.Id switch
        {
            "finanse" or "raty" or "powtarzanie" => "Opłaty",
            "przeniesienie" or "wznowienie" or "regulamin" or "harmonogram" => "Organizacja studiów",
            "legitymacja" or "dyplom" => "Dokumenty",
            "sekretariat" => "Kontakty", "erasmus" => "Mobilność", "wsparcie" => "Wsparcie",
            _ => "Inne"
        },
        Similarity = similarity
    };

    public static Material CreateExample(int number) => new()
    {
        Number = number, Id = $"przyklad-{number}", Title = $"Przykładowy materiał {number}",
        Category = "Przykład lokalny",
        Text = "To przykładowy wpis dodany przyciskiem i zapisany w lokalnej bazie SQLite. " +
               "Nie jest informacją uczelni i nie uczestniczy w wyszukiwaniu Gemma.",
        SourceUrl = "", VerifiedOn = null, Similarity = null
    };

    public static List<Material> ActiveResults(IEnumerable<SearchHit> rankedHits, IEnumerable<Material> savedMaterials)
    {
        var active = savedMaterials.ToDictionary(x => x.Id, StringComparer.Ordinal);
        return rankedHits.Where(hit => active.ContainsKey(hit.Fragment.Id)).Take(3).Select(hit =>
        {
            var saved = active[hit.Fragment.Id];
            return new Material
            {
                DatabaseId = saved.DatabaseId, Number = saved.Number, Id = saved.Id,
                Title = saved.Title, Text = saved.Text, SourceUrl = saved.SourceUrl,
                VerifiedOn = saved.VerifiedOn, Category = saved.Category, Similarity = hit.Similarity
            };
        }).ToList();
    }
}
