using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UkenSearch.App.Models;
using UkenSearch.App.Services;

namespace UkenSearch.App.ViewModels;

public sealed partial class MaterialFormViewModel : ObservableObject, IQueryAttributable
{
    private readonly MaterialDatabase _database;
    private int _databaseId;
    private int _number;
    private string _id = "";
    private bool _editing;
    private bool _editable = true;
    private FormErrors _errors = MaterialFormRules.Validate("", "", "", null, null);

    public MaterialFormViewModel(MaterialDatabase database) { _database = database; Validate(); }

    public IReadOnlyList<string> Categories { get; } = MaterialFormRules.Categories;
    [ObservableProperty] private string _pageTitle = "Nowa notatka";
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _studyYearText = "";
    [ObservableProperty] private string? _category;
    [ObservableProperty] private DateTime? _noteDate = DateTime.Today;
    [ObservableProperty] private string _place = "";
    [ObservableProperty] private string _locationMessage = "";
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(LocateCommand))]
    private bool _isLocating;
    [ObservableProperty] private string _titleError = "";
    [ObservableProperty] private string _textError = "";
    [ObservableProperty] private string _yearError = "";
    [ObservableProperty] private string _categoryError = "";
    [ObservableProperty] private string _dateError = "";
    [ObservableProperty] private string _error = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInteract))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    [NotifyCanExecuteChangedFor(nameof(LocateCommand))]
    private bool _isBusy;

    public bool CanInteract => !IsBusy;
    private bool CanLocate => !IsBusy && !IsLocating && _editable;
    private bool CanSave => CanLocate && _errors.IsValid;
    partial void OnPlaceChanged(string value) => LocationMessage = "";
    partial void OnTitleChanged(string value) => Validate();
    partial void OnTextChanged(string value) => Validate();
    partial void OnStudyYearTextChanged(string value) => Validate();
    partial void OnCategoryChanged(string? value) => Validate();
    partial void OnNoteDateChanged(DateTime? value) => Validate();

    private void Validate()
    {
        _errors = MaterialFormRules.Validate(Title, Text, StudyYearText, Category, NoteDate);
        (TitleError, TextError, YearError, CategoryError, DateError) =
            (_errors.Title, _errors.Text, _errors.Year, _errors.Category, _errors.Date);
        SaveCommand.NotifyCanExecuteChanged();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("Material", out var value) || value is not Material material) return;
        _editable = !MaterialCatalog.IsIndexed(material.Id) && material.DatabaseId > 0;
        if (!_editable)
        {
            Error = "Materiał UKEN ma gotowy wektor. Edytować można własne notatki.";
            LocateCommand.NotifyCanExecuteChanged();
            SaveCommand.NotifyCanExecuteChanged();
            return;
        }
        // Copy fields: cancelling must never mutate the object shown in details/list.
        _editing = true; _databaseId = material.DatabaseId; _number = material.Number; _id = material.Id;
        PageTitle = "Edycja notatki";
        Title = material.Title; Text = material.Text; Category = material.Category;
        StudyYearText = (material.StudyYear == 0 ? 1 : material.StudyYear).ToString(CultureInfo.InvariantCulture);
        NoteDate = material.NoteDate ?? DateTime.Today;
        Place = material.Place ?? "";
        Validate();
    }

    [RelayCommand(CanExecute = nameof(CanLocate))]
    private async Task LocateAsync(CancellationToken token)
    {
        if (!CanLocate) return;
        IsLocating = true;
        LocationMessage = "Ustalam lokalizację…";
        const string denied = "Brak zgody na lokalizację. Wpisz miejsce ręcznie lub zapisz notatkę bez niego.";
        const string unavailable = "Nie udało się ustalić lokalizacji. Wpisz miejsce ręcznie lub spróbuj ponownie.";
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status is not (PermissionStatus.Granted or PermissionStatus.Restricted))
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            token.ThrowIfCancellationRequested();
            if (status is not (PermissionStatus.Granted or PermissionStatus.Restricted))
            {
                LocationMessage = denied;
                return;
            }

            var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(15));
            var location = await Geolocation.Default.GetLocationAsync(request, token);
            token.ThrowIfCancellationRequested();
            if (location is null) { LocationMessage = unavailable; return; }
            Place = FormattableString.Invariant($"{location.Latitude:F5}, {location.Longitude:F5}");
            LocationMessage = "Pobrano współrzędne. Wybierz Zapisz, aby zachować je w notatce.";
        }
        catch (PermissionException) { LocationMessage = denied; }
        catch (FeatureNotEnabledException) { LocationMessage = "Lokalizacja jest wyłączona. Wpisz miejsce ręcznie."; }
        catch (FeatureNotSupportedException) { LocationMessage = "Urządzenie nie obsługuje lokalizacji. Wpisz miejsce ręcznie."; }
        catch (OperationCanceledException) { LocationMessage = token.IsCancellationRequested ? "" : unavailable; }
        catch (Exception) { LocationMessage = unavailable; }
        finally { IsLocating = false; }
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!CanSave) return;
        IsBusy = true; Error = "";
        try
        {
            var material = new Material
            {
                DatabaseId = _databaseId,
                Number = _number > 0 ? _number : await _database.GetNextNumberAsync(),
                Id = _id.Length > 0 ? _id : "note-" + Guid.NewGuid().ToString("N"),
                Title = Title.Trim(), Text = Text.Trim(), Category = Category!,
                Place = string.IsNullOrWhiteSpace(Place) ? null : Place.Trim(),
                StudyYear = int.Parse(StudyYearText, CultureInfo.InvariantCulture), NoteDate = NoteDate?.Date
            };
            await _database.SaveAsync(material);
            // A failed navigation retry updates this row instead of inserting a duplicate.
            _databaseId = material.DatabaseId; _number = material.Number; _id = material.Id;
            await Shell.Current.GoToAsync(_editing ? "../.." : "..");
        }
        catch (Exception ex) { Error = $"Nie można zakończyć zapisu: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanInteract))]
    private async Task CancelAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        LocateCommand.Cancel();
        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception ex) { Error = $"Nie można wrócić: {ex.Message}"; }
        finally { IsBusy = false; }
    }
}
