using SQLite;
using UkenSearch.App;
using UkenSearch.App.ViewModels;
using UkenSearch.App.Services;

internal static class FormChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var date = new DateTime(2026, 11, 29);
        var empty = MaterialFormRules.Validate("  ", "", "", null, null);
        check(!empty.IsValid && empty.Title.Length > 0 && empty.Text.Length > 0 &&
            empty.Year.Length > 0 && empty.Category.Length > 0 && empty.Date.Length > 0,
            "form rejects empty required fields with field-level messages");
        check(new[] { "19x1", "0", "7", "-1", "1.5", "999999999999" }
            .All(x => !MaterialFormRules.Validate("Notatka", "Treść", x, "Inne", date).IsValid),
            "study year rejects non-integers overflow and values outside 1 to 6");
        check(new[] { "1", "6" }.All(x => MaterialFormRules.Validate("Tytuł", "Treść", x, "Inne", date).IsValid),
            "valid note accepts both study-year boundaries");
        check(!MaterialFormRules.Validate(new string('a', 121), "Treść", "3", "Inne", date).IsValid &&
            !MaterialFormRules.Validate("Tytuł", new string('a', 4001), "3", "Inne", date).IsValid &&
            !MaterialFormRules.Validate("Tytuł", "Treść", "3", "Nieznana", date).IsValid,
            "form rejects excessive text and categories outside the picker");
        check(MaterialCatalog.CreateLibrary().All(x => MaterialCatalog.IsIndexed(x.Id)) &&
            !MaterialCatalog.IsIndexed("note-local") && !MaterialCatalog.IsIndexed("przyklad-13"),
            "prepared source identities are protected while legacy and new notes are editable");

        var directory = Path.Combine(Path.GetTempPath(), "uken-form-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "materials.db3");
        try
        {
            // Reproduce the L06 schema, then let the real service migrate it in place.
            using (var old = new SQLiteConnection(path))
            {
                old.Execute("CREATE TABLE Material (DatabaseId INTEGER PRIMARY KEY AUTOINCREMENT, Number INTEGER, Id TEXT, Title TEXT, Text TEXT, SourceUrl TEXT, VerifiedOn BIGINT, Category TEXT)");
                old.Execute("INSERT INTO Material (Number, Id, Title, Text, SourceUrl, Category) VALUES (13, 'przyklad-13', 'Stara notatka', 'Treść', '', 'Przykład lokalny')");
                old.Execute("PRAGMA user_version = 1");
            }
            int id;
            await using (var database = new MaterialDatabase(path))
            {
                var rows = await database.GetAllAsync();
                check(rows.Count == 1 && rows[0].Title == "Stara notatka" && rows[0].StudyYear == 0 && rows[0].NoteDate is null,
                    "L06 database gains form columns without reseeding or losing existing data");
                var note = rows[0]; id = note.DatabaseId;
                note.Title = "Dokumenty do stypendium — aktualizacja";
                note.StudyYear = 3; note.NoteDate = date; note.Category = "Dokumenty";
                await database.SaveAsync(note);
            }
            await using (var reopened = new MaterialDatabase(path))
            {
                var rows = await reopened.GetAllAsync();
                check(rows.Count == 1 && rows[0].DatabaseId == id && rows[0].Id == "przyklad-13" &&
                    rows[0].Title.EndsWith("aktualizacja") && rows[0].StudyYear == 3 && rows[0].NoteDate == date &&
                    rows[0].Category == "Dokumenty" && !rows[0].HasSource && !rows[0].HasSimilarity,
                    "edited note retains identity count and new field values after reopening");
            }

            // Start the next upgrade from an actual L07 row with an existing study year and date.
            using (var old = new SQLiteConnection(path))
                old.Execute("ALTER TABLE Material DROP COLUMN Place");
            await using (var upgraded = new MaterialDatabase(path))
            {
                var note = (await upgraded.GetAllAsync()).Single();
                check(!note.HasPlace && note.StudyYear == 3 && note.NoteDate == date && note.DatabaseId == id,
                    "L07 notes gain an optional place without losing their original fields");
                note.Place = "50.07300, 19.91000";
                await upgraded.SaveAsync(note);
            }
            await using (var reopened = new MaterialDatabase(path))
            {
                var note = (await reopened.GetAllAsync()).Single();
                check(note.HasPlace && note.Place == "50.07300, 19.91000" && note.DatabaseId == id,
                    "location survives closing and reopening the SQLite database");
                note.Place = "Budynek główny, sala 32";
                await reopened.SaveAsync(note);
                var edited = (await reopened.GetAllAsync()).Single();
                check(edited.HasPlace && edited.Place == note.Place && edited.DatabaseId == id,
                    "manual place replaces coordinates without duplicating a note");
                edited.Place = null;
                await reopened.SaveAsync(edited);
                check(!(await reopened.GetAllAsync()).Single().HasPlace,
                    "clearing an optional place is persisted");
            }
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
}
