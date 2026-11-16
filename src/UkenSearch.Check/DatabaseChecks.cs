using UkenSearch.App;
using UkenSearch.App.Services;
using UkenSearch.Core;

internal static class DatabaseChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var directory = Path.Combine(Path.GetTempPath(), "uken-sqlite-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "materials.db3");
        try
        {
            int removedNumber;
            string removedId;
            await using (var database = new MaterialDatabase(path))
            {
                var reads = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => database.GetAllAsync()));
                var seeded = reads[0];
                check(reads.All(x => x.Count == 12) && seeded.All(x => x.DatabaseId > 0) &&
                    seeded.Select(x => x.DatabaseId).Distinct().Count() == 12 &&
                    seeded.Select(x => x.Id).SequenceEqual(Corpus.Load().Select(x => x.Id)),
                    "SQLite concurrent initialization seeds one catalog with persistent identities");

                var first = MaterialCatalog.CreateExample(await database.GetNextNumberAsync());
                await database.SaveAsync(first);
                var second = MaterialCatalog.CreateExample(await database.GetNextNumberAsync());
                await database.SaveAsync(second);
                check(first.DatabaseId > 0 && second.DatabaseId > first.DatabaseId &&
                    first.Id != second.Id && (await database.GetAllAsync()).Count == 14,
                    "SQLite inserts assign distinct primary keys and example numbers");
                first.Title = "Zapisana zmiana";
                first.Similarity = 0.91f;
                await database.SaveAsync(first);
                var updated = (await database.GetAllAsync()).Single(x => x.DatabaseId == first.DatabaseId);
                check(updated.Title == first.Title && !updated.HasSimilarity &&
                    (await database.GetAllAsync()).Count == 14,
                    "SQLite update preserves identity without persisting query similarity");
                removedNumber = second.Number;
                removedId = second.Id;
                await database.DeleteAsync(second);
            }
            await using (var database = new MaterialDatabase(path))
            {
                var saved = await database.GetAllAsync();
                check(saved.Count == 13 && saved.Any(x => x.Title == "Zapisana zmiana") &&
                    saved.All(x => x.Id != removedId), "SQLite additions updates and deletion survive reopening");
                check(await database.GetNextNumberAsync() > removedNumber,
                    "deleted example numbers are not reused after reopening");

                var ranked = Corpus.Load().Select((x, i) => new SearchHit(x, 1f - i / 20f)).ToArray();
                await database.DeleteAsync(saved.Single(x => x.Id == ranked[0].Fragment.Id));
                var active = await database.GetAllAsync();
                var results = MaterialCatalog.ActiveResults(ranked, active);
                check(results.Select(x => x.Id).SequenceEqual(ranked.Skip(1).Take(3).Select(x => x.Fragment.Id)) &&
                    results.All(x => x.DatabaseId == active.Single(y => y.Id == x.Id).DatabaseId && x.HasSimilarity) &&
                    active.All(x => !x.HasSimilarity),
                    "search excludes removed source and refills top three with SQLite identities");
                foreach (var row in active) await database.DeleteAsync(row);
            }
            await using (var database = new MaterialDatabase(path))
            {
                check((await database.GetAllAsync()).Count == 0, "empty SQLite catalog stays empty after reopening");
                var example = MaterialCatalog.CreateExample(await database.GetNextNumberAsync());
                await database.SaveAsync(example);
                var rows = await database.GetAllAsync();
                check(rows.Count == 1 && rows[0].Id == example.Id &&
                    MaterialCatalog.ActiveResults(Corpus.Load().Select(x => new SearchHit(x, 1f)), rows).Count == 0,
                    "adding after clearing works and local examples receive no invented embedding");
            }
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
}
