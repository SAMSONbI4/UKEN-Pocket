using System.Globalization;

namespace UkenSearch.App.ViewModels;

// Shared by the form and the headless checks; Numeric keyboard alone is not validation.
internal static class MaterialFormRules
{
    public static readonly string[] Categories =
        ["Organizacja studiów", "Dokumenty", "Opłaty", "Kontakty", "Mobilność", "Wsparcie", "Inne", "Przykład lokalny"];

    public static FormErrors Validate(string title, string text, string year, string? category, DateTime? date) => new(
        string.IsNullOrWhiteSpace(title) ? "Podaj tytuł." : title.Trim().Length > 120 ? "Tytuł: maksymalnie 120 znaków." : "",
        string.IsNullOrWhiteSpace(text) ? "Podaj treść notatki." : text.Trim().Length > 4000 ? "Treść: maksymalnie 4000 znaków." : "",
        !int.TryParse(year, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? "Wpisz rok studiów cyframi."
            : number is < 1 or > 6 ? "Rok studiów musi być od 1 do 6." : "",
        category is null || !Categories.Contains(category) ? "Wybierz kategorię." : "",
        date is null ? "Wybierz datę notatki." : "");
}

internal sealed record FormErrors(string Title, string Text, string Year, string Category, string Date)
{
    public bool IsValid => Title.Length + Text.Length + Year.Length + Category.Length + Date.Length == 0;
}
