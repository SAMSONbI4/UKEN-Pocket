using SQLite;

namespace UkenSearch.App.Models;

// SQLite identity is separate from the stable ID used by the prepared Gemma index.
public class Material
{
    [PrimaryKey, AutoIncrement]
    public int DatabaseId { get; set; }
    public int Number { get; set; }
    [Indexed(Unique = true)]
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public DateTime? VerifiedOn { get; set; }
    public string Category { get; set; } = "";
    public int StudyYear { get; set; }
    public DateTime? NoteDate { get; set; }
    public string? Place { get; set; }
    [Ignore]
    public bool HasPlace => !string.IsNullOrWhiteSpace(Place);
    [Ignore]
    public float? Similarity { get; set; }

    [Ignore]
    public bool HasSource => Uri.TryCreate(SourceUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https";
    [Ignore]
    public bool HasSimilarity => Similarity.HasValue;
    [Ignore]
    public string SourceDisplay => HasSource ? SourceUrl : "Notatka lokalna — nie jest informacją uczelni";
}
