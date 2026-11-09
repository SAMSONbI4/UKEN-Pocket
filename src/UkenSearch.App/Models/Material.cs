namespace UkenSearch.App.Models;

// UI data only. Local examples do not change the prepared Gemma index.
public class Material
{
    public int Number { get; set; }
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public DateTime? VerifiedOn { get; set; }
    public string Category { get; set; } = "";
    public float? Similarity { get; set; }

    public bool HasSource => Uri.TryCreate(SourceUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https";
    public bool HasSimilarity => Similarity.HasValue;
    public string SourceDisplay => HasSource ? SourceUrl : "Brak źródła — przykład lokalny";
}
