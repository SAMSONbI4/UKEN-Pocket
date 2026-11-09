using System.Globalization;
using UkenSearch.Core;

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

    public static SourceFragment? Find(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && number >= 1 && number <= Materials.Count ? Materials[number - 1] : null;
}
