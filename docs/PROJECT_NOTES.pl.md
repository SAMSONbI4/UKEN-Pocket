# UKEN Search — dokumentacja techniczna i materiały do zajęć

Dokumentacja rozwinięta. [Strona projektu UKEN Pocket](../README.md).
Polecenia uruchamiaj z głównego katalogu repozytorium, nie z docs/.

Autor: **Mykola Pozniakov**, nr albumu **180078**, grupa **3**.
Kontakt uczelniany: s180078@student.uken.krakow.pl.

Wersja 0.9 aplikacji w C#/.NET MAUI dla Windows x64 i Android ARM64.

## L08 — miejsce spotkania w notatce

Wybierz **Dodaj notatkę** i uzupełnij wymagane pola. W polu **Miejsce** możesz
wpisać nazwę budynku lub sali. Dopiero po naciśnięciu **Użyj mojej lokalizacji**
aplikacja sprawdza uprawnienie `LocationWhenInUse` i w razie potrzeby prosi o zgodę.

Po odmowie formularz wyświetla komunikat i zachowuje wpisane dane. Nadal można
wpisać miejsce ręcznie albo zostawić je puste. Po uzyskaniu zgody komenda
`LocateAsync` w `MaterialFormViewModel.cs` pobiera jeden odczyt z limitem 15 sekund.
Wyjście z formularza anuluje odczyt. Przycisk **Zapisz** zapisuje wartość
`Material.Place` w SQLite. Współrzędne widać na liście i w szczegółach notatki.
Gemma nadal przeszukuje wyłącznie materiały UKEN.

Na emulatorze Androida (API 37, x86_64) po odmowie zapisano ręcznie „Biblioteka UKEN”.
Po edycji tej samej notatki i udzieleniu zgody zapisano testowe współrzędne
50.07300, 19.91000. Po ponownym uruchomieniu na liście było 13 pozycji,
w tym notatka z tymi współrzędnymi. Test na fizycznym telefonie pozostaje do wykonania.

Commit „Spotkanie 8: funkcja telefonu”. Polecenie `./package-lab.ps1 -List 8` tworzy ZIP z historią Git.

## L07 — formularz własnych notatek

Przycisk **Dodaj notatkę** otwiera `MaterialFormPage` z `MaterialFormViewModel`.
Obie klasy są AddTransient; trasa jest w AppShell. Kod strony ustawia tylko BindingContext.
Formularz ma cztery typy kontrolek: Entry (tytuł i rok studiów), Editor (treść),
Picker (kategoria), DatePicker (data notatki, DateTime? zgodnie z .NET 10).

ViewModel wywołuje `MaterialFormRules.Validate` w konstruktorze i po zmianie pól.
Sprawdza wymagane wartości, długość tytułu do 120 i treści do 4000 znaków,
kategorię z listy i całkowity rok studiów od 1 do 6. Rok pozostaje tekstem aż do
poprawnego zapisu. Komunikaty są przy polach; `SaveCommand.CanExecute` wyłącza
Zapisz przy błędach. `NotifyCanExecuteChanged()` odświeża ten warunek.

Edytuj w szczegółach przekazuje cały Material. Formularz kopiuje pola i pamięta
DatabaseId, Id i Number. Zapis zachowuje je i aktualizuje jeden wiersz, po czym
wraca `../..` do odświeżanej listy. Anuluj wraca `..` bez zmiany obiektu ani bazy.
Szczegóły używają TryGetValue i zachowują materiał, gdy powrót nie ma parametru.

Nowe kolumny StudyYear i NoteDate są dodawane przy otwarciu bazy L06, bez usuwania
wierszy. Data własnej notatki jest niezależna od VerifiedOn źródła UKEN. Materiały
z gotowymi wektorami mają zablokowaną edycję tekstu; nowe i stare lokalne notatki
można edytować. Notatki nie wchodzą do wyszukiwania Gemma.

Pokaz L07: Dodaj notatkę → wpisz tytuł, treść, wybierz kategorię → rok 19x1
(błąd, Zapisz nieaktywny) → popraw na 3 → wybierz datę → Zapisz. Otwórz notatkę,
Edytuj tytuł i zapisz: licznik bez zmiany, ta sama pozycja. Zmień ponownie i Anuluj:
szczegóły zachowują zapisany tekst. Zamknij aplikację i uruchom ponownie.

Weryfikacja 29.11.2026: 33/33 kontroli, Windows x64 i podpisany APK Android ARM64
0.8/code8. Sprawdzono na Windows: 12 → dodanie → 13, edycja nadal 13/numer 14,
anulowanie bez zmiany, po restarcie nadal 13 i zmieniony tytuł. Test migracji L06
zachowuje stare dane. Kontrola Gemma offline: top1 4/6, top3 5/6. Test telefonu
pozostaje do wykonania; znane ostrzeżenie SQLite opisano w README.

Commit: `Spotkanie 7: formularz`. `./package-lab.ps1 -List 7` tworzy ZIP z `.git`.
Do Teams / Lista kontrolna 7: `180078_lista7.zip` i wypełniona `180078_lista7.docx`.
Ostatnie pole karty pozostaje puste do samodzielnego wysłania w Teams.
PC przygotowuje bazę: teksty UKEN, źródła i wektory EmbeddingGemma 2 **Text 270M**.
Plik `knowledge.uken` jest dołączany do APK i aplikacji Windows podczas kompilacji.
Urządzenie wczytuje gotową bazę; model na urządzeniu oblicza tylko wektor pytania.
Wspólny kod wyszukiwania znajduje się w `src/UkenSearch.Core`.

## Opis projektu na zajęcia

**UKEN Search** jest aplikacją dla studentów UKEN szukających informacji organizacyjnych
w materiałach uczelni. Zwraca odpowiednie fragmenty i linki do źródeł. Poniżej
znajdują się opis projektu i model danych rozwinięty w liście kontrolnej 4.

Podstawową rzeczą w aplikacji jest **materiał uczelni**. Publiczna klasa
`Models/Material.cs` ma dziewięć właściwości danych z `get; set;`:

| Pole | Typ C# | Znaczenie | Stan |
| --- | --- | --- | --- |
| `DatabaseId` | `int` | Klucz SQLite: PrimaryKey, AutoIncrement | Dodany w L06; Id tekstowe pozostaje bez zmian |
| `Number` | `int` | Numer w bieżącym katalogu | Wdrożone w Material |
| `Id` | `string` | Stały identyfikator fragmentu | Zachowany z SourceFragment |
| `Title` | `string` | Tytuł materiału | Istnieje |
| `Text` | `string` | Treść informacji | Istnieje |
| `SourceUrl` | `string` | Adres oficjalnego źródła | Istnieje |
| `VerifiedOn` | `DateTime?` | Data sprawdzenia źródła | Data istniejącego pakietu; null dla lokalnego przykładu |
| `Category` | `string` | Opłaty, Dokumenty, Kontakty itd. | Wdrożone jako tekst zgodnie ze ściągą L04 |
| `StudyYear` | `int` | Rok studiów | L07, wartość 1–6 dla nowych notatek |
| `NoteDate` | `DateTime?` | Data notatki | L07, niezależna od daty weryfikacji źródła |
| `Place` | `string?` | Nazwa miejsca lub współrzędne | L08, puste pole oznacza null |
| `Similarity` | `float?` | Cosinus dla danego zapytania | null w katalogu, liczba w wynikach Gemma |

MaterialCatalog tworzy obiekty z istniejącego corpus.json. Data nie jest datą
dzisiejszą: pochodzi ze stanu materiałów 2026-10-25. Kategorie dodano w warstwie UI.
Format knowledge.uken i gotowe wektory pozostają bez zmian. Pomocnicze właściwości
HasSource, HasSimilarity i SourceDisplay służą prezentacji, nie są dodatkowymi danymi.

## Strona główna i lista 2

Główny `Grid` w `MainPage.xaml` zachowuje wiersze `Auto,*,Auto`: nagłówek, przewijaną
treść i stałe przyciski. L04 zastępuje statyczny przykład i BindableLayout jednym
CollectionView wewnątrz wiersza `*`, bez nadrzędnego ScrollView.

`App.xaml` dołącza `Colors.xaml` i `Styles.xaml`. Zmieniono `Primary` i `PrimaryDark`,
dodano kolory `UkenBackground`, `UkenInk` oraz pozostałe kolory jasnego i ciemnego motywu.
Styl z kluczem `UkenButton` jest użyty bezpośrednio na przyciskach **Uruchom model**
i **Szukaj**, a `UkenCard` na kartach. Pozostałe przyciski używają stylu pochodnego.
Własna grafika `Resources/Images/uken_search.svg` przedstawia budynek i lupę;
jest zasobem `MauiImage`, używanym w XAML jako `uken_search.png`.

Repozytorium Git obejmuje tylko ten projekt. Historia zawiera osobny etap README
i etap strony głównej. Archiwum do zajęć tworzy `./package-lab.ps1`:
`submission/180078_lista2.zip` zawiera rozwiązania, źródła i `.git`, bez modelu,
SDK, `bin`, `obj` i gotowych publikacji. Kartę Word należy dołączyć jako osobny plik.

## Nawigacja i lista 4

`App.CreateWindow` uruchamia `AppShell`. Dwie karty to **Szukaj** (zachowana
MainPage) i **O aplikacji** (AboutPage). Każda ma tytuł, trasę i lokalną ikonę SVG.
AboutPage pokazuje wersję z AppInfo, autora i cel aplikacji w stylach z listy 2.

Pierwszy start zapisuje **12 materiałów** w SQLite; kolejne odczytują zapisany katalog. Kolekcja
`ObservableCollection<Material>` jest w istniejącym SearchViewModel, który pozostaje
BindingContext strony; nie cofamy działającego MVVM do `BindingContext = this`.
`x:DataType` strony to SearchViewModel, DataTemplate ma typ Material, a strona szczegółów MaterialDetailsViewModel.
Każdy wiersz pokazuje związane tytuł, kategorię, numer oraz wynik podobieństwa,
jeśli pochodzi z wyszukiwania. EmptyView opisuje pustą listę.

Dotknięcie karty wywołuje OpenMaterialCommand przez RelativeSource do SearchViewModel.
Parametr `{Binding .}` przekazuje **cały obiekt** do ShellNavigationQueryParameters["Material"].
MaterialDetailsViewModel odbiera go przez IQueryAttributable i ustawia wygenerowaną
właściwość Material. Szczegóły używają np. `{Binding Material.Title}`.
Wszystkie osiem pól widać przez Binding; datę i liczby formatuje StringFormat.
Nie ma SelectionChanged ani zerowania zaznaczenia. **Wróć** to BackCommand z GoToAsync("..").

MaterialCatalog przypisuje numery według kolejności bieżącego corpus.json: np.
sekretariat = 10, mobilność = 12. Numer nie zależy od miejsca w rankingu.
Istniejące tekstowe identyfikatory i knowledge.uken nie zmieniają się. Numery są
oznaczeniami tej wersji katalogu, nie trwałymi identyfikatorami między aktualizacjami.
Wspólna blokada zapobiega otwarciu kilku stron po szybkich dotknięciach wyników.

**Dodaj przykład** zapisuje nowy Material przez serwis SQLite i odświeża widok.
Przykład ma unikalny numer/Id, nie ma oficjalnego źródła, daty weryfikacji ani
embeddingu. Jest oznaczony jako lokalny i pozostaje po zamknięciu aplikacji.
Nie zmienia pakietu wektorów UKEN i nie jest przeszukiwany przez Gemma.
**Wszystkie materiały** wczytuje aktualny katalog z bazy, wraz z przykładami.

Shell zachowuje stronę Szukaj wraz z pytaniem, wynikami i instancją modelu.
Pozostałe strony nie tworzą SemanticSearch. L05 zastąpiła QueryProperty przez
IQueryAttributable. Zachowano częściowy trimming (`TrimMode=partial`), bez NativeAOT.

Pokaz L04: Wszystkie materiały → dotknij wiersza → sprawdź wszystkie pola → Wróć
→ ten sam wiersz ponownie → Wróć → Dodaj przykład → otwórz nowy wpis.
Następnie uruchom model i wyszukaj sekretariat: trzy wyniki, właściwe szczegóły,
powrót i zmiana kart bez ponownego ładowania modelu.
ZIP na listę 4: `./package-lab.ps1 -List 4`. Wynik: `submission/180078_lista4.zip`.
Do Teams / Lista kontrolna 4 dołącz osobno `180078_lista4.docx` z prawdziwymi zrzutami.

## MVVM — lista kontrolna 5

Pakiet **CommunityToolkit.Mvvm 8.4.2**. Oba ViewModele są `public partial`
i dziedziczą po ObservableObject. `[ObservableProperty] private int _materialCount`
generuje właściwość MaterialCount; CollectionChanged przypisuje do niej Results.Count.
Nagłówek ma Binding do tej właściwości: 12 na starcie, 13 po Dodaj przykład,
3 po wyszukaniu. UI dostaje powiadomienie PropertyChanged bez ręcznego odświeżania.

`[RelayCommand]` generuje polecenia dodawania, katalogu, wyszukiwania, otwierania
szczegółów, powrotu i źródła. CanExecute blokuje operacje kolidujące z pracą modelu.
Operacje asynchroniczne nie uruchamiają drugiej kopii tego samego polecenia.

MauiProgram rejestruje SearchViewModel i MainPage jako **singleton**, a
MaterialDetailsViewModel i MaterialDetailsPage jako **transient**. W L05 code-behind obu
stron zawierał tylko konstruktor. L06 dodaje OnAppearing do MainPage, zgodnie z kartą.
Przewijanie jest małym zachowaniem widoku CollectionViewScroll; ViewModel nie
przechowuje kontrolki. Przy pierwszym uruchomieniu pole pytania pozostaje widoczne.

Pokaz L05: uruchom aplikację → licznik 12 → Dodaj przykład → licznik 13 →
dotknij nowego wpisu → Wróć → dotknij go ponownie. Pokaż MainPage.xaml.cs,
MaterialCount w SearchViewModel i cztery rejestracje DI w MauiProgram.cs.
Następnie pokaż działający model i zachowanie wyników po zmianie kart.

ZIP: `./package-lab.ps1 -List 5`, wynik `submission/180078_lista5.zip` z `.git`.
Do Teams / Lista kontrolna 5 dołącz ZIP i osobno wypełnioną kartę `180078_lista5.docx`.
Ostatni checkbox łączy commit i wysłanie do Teams: zaznacz go dopiero po wysłaniu.
Od L06 przykłady są już zapisywane w SQLite, jak opisano poniżej.

Ostrzeżenia MVVMTK0045 (pola ObservableProperty na Windows) i XC0025 (RelativeSource)
są opisane w karcie L05. Projekt nie korzysta z NativeAOT. Nie są to błędy kompilacji.

## SQLite — lista kontrolna 6

Pakiety z karty: **sqlite-net-pcl 1.9.172**, **SQLitePCLRaw.bundle_green 2.1.10**.
`Services/MaterialDatabase.cs` ma jedno leniwie otwierane SQLiteAsyncConnection.
Ścieżkę `FileSystem.AppDataDirectory/materials.db3` przekazuje rejestracja singleton
w MauiProgram. Serwis udostępnia GetAllAsync, SaveAsync i DeleteAsync. Save wstawia
obiekt z DatabaseId = 0, a istniejący aktualizuje.

Klucz `[PrimaryKey, AutoIncrement] int DatabaseId` jest oddzielony od tekstowego
Id fragmentu, aby zachować zgodność z gotowymi wektorami. Similarity i właściwości
prezentacyjne mają `[Ignore]`. Znacznik PRAGMA user_version zapobiega ponownemu
wstawieniu przykładów po celowym usunięciu wszystkich wierszy.

ViewModele otrzymują serwis w konstruktorach. Kolekcja startuje pusta.
MainPage.OnAppearing wywołuje LoadCommand: zarówno na starcie, jak i po powrocie.
Dodaj przykład tworzy nowy obiekt, zapisuje go przez await i odczytuje listę.
Usuń materiał pyta przez DisplayAlertAsync (.NET 10); Anuluj nie zmienia danych,
a Usuń zapisuje usunięcie i wraca do listy. Licznik aktualizuje się automatycznie.

Wyniki Gemma są łączone z SQLite po tekstowym Id. Usunięty materiał nie pojawia się
w wynikach; następny aktywny wynik uzupełnia pierwszą trójkę. Powrót i zmiana kart
zachowują pytanie, ranking i załadowany model. Plik knowledge.uken pozostaje niezmieniony.

Pokaz L06: Dodaj przykład → zamknij okno X → uruchom ponownie → otwórz przykład →
Usuń materiał → Anuluj → Usuń materiał → Usuń → licznik maleje → zamknij i uruchom
ponownie: wpis nie wraca. Pokaż serwis, DatabaseId, DI oraz OnAppearing.
Commit: `Spotkanie 6: baza SQLite`. ZIP: `./package-lab.ps1 -List 6`.
Do Teams / Lista kontrolna 6: `180078_lista6.zip` i `180078_lista6.docx`.
Ostatniego pola kontrolnego nie zaznaczamy przed samodzielnym wysłaniem do Teams.

Ograniczenie zależności: natywna biblioteka z wersji podanych w karcie zgłasza
NU1903 ([CVE-2025-6965](https://github.com/advisories/GHSA-2m69-gcr7-jv3q)).
Prototyp nie przyjmuje kodu SQL ani importowanych baz. Przed wdrożeniem poza zajęciami
należy przejść na aktualny natywny SQLite; ostrzeżenie nie jest wyciszone.

## Uruchomienie na Windows

Uruchom `Start-Windows.bat` po zbudowaniu aplikacji. Gotowy program znajduje się w
`artifacts/windows/UkenSearch.App.exe`; przy przenoszeniu skopiuj cały katalog Windows,
nie sam plik EXE. Publikacja zawiera .NET i Windows App SDK.
W przypadku archiwum `UkenSearch-Windows-x64.zip` rozpakuj cały plik ZIP i uruchom
`UkenSearch.App.exe` w rozpakowanym katalogu.

1. Kliknij **Uruchom model**. Pierwsze uruchomienie pobiera około 165 MB z Hugging Face.
2. Poczekaj na sprawdzenie SHA256 i załadowanie modelu. Gotowe wektory są już w aplikacji;
   materiały nie są indeksowane na telefonie ani w aplikacji Windows.
3. Wpisz pytanie po polsku i kliknij **Szukaj**. Możesz użyć przycisku przykładowego pytania.
4. Zobacz trzy wyniki, podobieństwo cosinusowe i czas. Dotknij wiersza, aby zobaczyć
   pełny fragment i otworzyć źródło.
5. Po przygotowaniu można odłączyć internet. Model jest zapisany w danych aplikacji.

Można również wybrać **Wczytaj plik** i wskazać oficjalny plik
`embeddinggemma-2-text-270m.litertlm`. Przy imporcie obowiązuje ten sam rozmiar i SHA256.
Plik pobrany podczas testów na tym komputerze jest w `.tools/models/`.
Nie wybieraj wariantów Vision, 740M ani plików skompilowanych dla konkretnego NPU.

## Android

Pakiet z `artifacts/android/*-Signed.apk` jest przeznaczony dla **Android 8+ ARM64**.
To podpis developerski do demonstracji, nie publikacja w sklepie.
Instalacja przez USB: `adb install -r <ścieżka-do-Signed.apk>`.
Po instalacji użyj tych samych przycisków co na Windows. Pierwsze pobranie wymaga internetu.
Model i dane nie są wysyłane do usługi AI. Link do źródła otwiera przeglądarkę i wymaga sieci.
Wersja 0.5 ma wyższy numer pakietu i ten sam identyfikator/podpis developerski co 0.4;
można zainstalować ją jako aktualizację, zachowując pobrany model w danych aplikacji.

## Przygotowanie bazy na PC

1. Zmień teksty i źródła w `src/UkenSearch.Core/Data/corpus.json`.
2. Ustaw datę sprawdzenia materiałów w `Corpus.SnapshotDate` w `Corpus.cs`.
3. Uruchom `./build.ps1 -Target Prepare`.
4. Zbuduj APK lub aplikację Windows. Oba warianty zawierają ten sam pakiet wiedzy.

Narzędzie `UkenSearch.Prepare` uruchamia model na PC i zapisuje plik
`src/UkenSearch.Core/Data/knowledge.uken`. Aktualna baza ma **41 194 bajty**:
12 wektorów po 768 float32 (36 864 bajty) oraz teksty, źródła i metadane.
Format ma jawny numer wersji, identyfikator konfiguracji encodera, hash modelu,
hash tekstów i hash danych wektorowych. Odczyt sprawdza zgodność i integralność.
Wektory są binarne float32 little-endian, bez serializacji liczb jako JSON.
Zapis odbywa się do pliku `.part`; gotowy pakiet zastępuje poprzedni dopiero po odczycie kontrolnym.

Przy niezmienionych tekstach, dacie i konfiguracji gotowy pakiet jest używany ponownie.
`./build.ps1 -Target Prepare -ForcePrepare` wymusza przeliczenie. W tej prostej wersji
zmiana materiałów powoduje przeliczenie całej bazy na PC. Komendy budujące aplikację
same uruchamiają sprawdzenie/przygotowanie bazy, więc osobny krok Prepare jest opcjonalny.

## Późniejszy serwer

Obecnie rolę przygotowania danych pełni konsolowe narzędzie na PC; nie trzeba utrzymywać
działającej usługi. W przyszłości to samo narzędzie może działać na serwerze i publikować
plik `knowledge.uken` przez HTTPS. Format pliku nie zależy od transportu, a Core czyta go
ze strumienia. W aplikacji trzeba będzie dodać pobranie, bezpieczną podmianę i odczyt
lokalnie pobranego pakietu zamiast zasobu w APK. Ten klient aktualizacji nie jest jeszcze zaimplementowany.
Do tego czasu zmiana bazy wymaga nowej kompilacji i aktualizacji aplikacji.
Model w urządzeniu musi odpowiadać modelowi użytemu do przygotowania wektorów.

## Budowanie

Wymagane: .NET SDK 10, workloady `maui-windows` i `maui-android`.
SDK jest przypięty w `global.json`. Skrypt używa lokalnego SDK z `.tools/dotnet`, jeśli istnieje;
w przeciwnym razie korzysta z `dotnet` dostępnego w PATH.
Android wymaga dodatkowo zgodnego Android SDK oraz JDK 21.

```powershell
dotnet workload install maui-windows maui-android
./build.ps1 -Target Prepare
./build.ps1 -Target Windows
./build.ps1 -Target Android -AndroidSdk 'C:/path/to/Android/Sdk' -JavaSdk 'C:/path/to/jdk-21'
./build.ps1 -Target Unit
./build.ps1 -Target Check
```

Otwórz rozwiązanie `UkenSearch.sln` (dostępny jest również format `.slnx`).
Projekt aplikacji: `src/UkenSearch.App/UkenSearch.App.csproj`.
Do otwarcia w IDE wymagane jest środowisko obsługujące .NET 10 MAUI.
Aktualny zakres wieloplatformowy to Windows i Android; iOS/macOS nie są skonfigurowane.

## Struktura

- `UkenSearch.App`: trzy strony XAML, nawigacja Shell, katalog numerów, model widoku
  wyszukiwania i polecenia; postęp, anulowanie, import modelu i linki do źródeł.
  MVVM wyszukiwania bez dodatkowej biblioteki; obsługa szczegółów w code-behind.
- `UkenSearch.Core/ModelFile.cs`: pobieranie/import do `.part`, weryfikacja rozmiaru i SHA256,
  następnie podmiana pliku. Przerwane lub uszkodzone pobranie nie jest używane do inferencji.
- `UkenSearch.Core/SemanticSearch.cs`: lokalny encoder, prefiksy wyszukiwania/dokumentu,
  odczyt gotowych wektorów 768D, obliczenie wektora pytania, cosinus i ranking top 3.
  Nie wykonuje obliczania wektorów dokumentów. Operacje modelu są serializowane.
- `UkenSearch.Core/KnowledgePackage.cs`: wersjonowany format tekstów i wektorów, odczyt
  zasobu z aplikacji lub dowolnego strumienia, walidacja zgodności z modelem i sum kontrolnych.
- `UkenSearch.Core/EncoderSettings.cs`: wspólna konfiguracja modelu dla PC i urządzenia.
- `UkenSearch.Prepare`: narzędzie C# na PC; kodowanie dokumentów, kontrola aktualności,
  zapis i weryfikacja pakietu. Przyjmuje `--corpus`, `--output`, `--model`, `--snapshot`, `--force`.
- `UkenSearch.Core/Data/corpus.json`: 12 ręcznie opracowanych polskich streszczeń informacji
  z oficjalnych stron UKEN, sprawdzonych 25.10.2026; nie są to cytaty ani automatycznie pobrane dokumenty.
- `UkenSearch.Check`: sprawdzenia logiki i prawdziwa inferencja z zestawem sześciu pytań.

## Model i biblioteki

- Model: [EmbeddingGemma 2 Text 270M](https://huggingface.co/litert-community/embeddinggemma-2-text-270m-litert-lm),
  Apache-2.0, INT4, 164 626 432 bajty. Rewizja `9be6e8b90982095dc05c2bd162e4b954ee4dbac7`.
- SHA256: `2d079ee2f6f066b1f368e8d7c819f55214eaef1d0513b312321901f30ab286fb`.
- `SentenceTransformers.EmbeddingGemma2` 26.10.6453, MIT, Curiosity GmbH:
  [repozytorium implementacji C#](https://github.com/curiosity-ai/sentence-transformers-sharp).
  To **zewnętrzna implementacja**, a nie oficjalny SDK Google.
  Odczytuje oryginalny model LiteRT-LM, wykonując obliczenia w C#.
  Pakiet bazowy ma też zależności ML.NET/ONNX, ale ta ścieżka modelu ich nie używa do inferencji.
- .NET MAUI 10.0.0 (MIT), zależności modelu pobierane przez NuGet.
  MessagePack 3.1.12 jest przypięty bezpośrednio zamiast starszej zależności przechodniej.
- Projekt i demonstracyjne streszczenia przygotowano z pomocą AI. Należy przeczytać i rozumieć kod przed prezentacją.

## Granice tego etapu

Nie ma jeszcze parsowania BIP/PDF, odpytywania USOS ani aktualizacji stron.
Pakiet wektorów jest plikiem binarnym; SQLite przechowuje osobno edytowalny katalog.
Gotowe wektory dokumentów są odczytywane z pakietu przy uruchomieniu i przechowywane w RAM.
Rozmiar pobrania nie jest rozmiarem pamięci operacyjnej; zużycie RAM zależy od urządzenia i runtime.

Wyniki zawierają do trzech najbliższych, nieusuniętych fragmentów, nawet dla pytania spoza bazy.
Nie ma progu odrzucania ani gwarancji, że którykolwiek wynik odpowiada na pytanie.
Wynik podobieństwa **nie jest procentem poprawności**. Tekst źródłowy może się zdezaktualizować.

## Weryfikacja

Test C# na Windows x64: przygotowano 12 wektorów na PC, zapisano pakiet, ponownie go
odczytano i porównano wartości float32 bez utraty dokładności. Test wyszukiwania używa
gotowych wektorów z zasobu aplikacji i generuje lokalnie tylko 6 wektorów pytań.
Użyto istniejącego, zweryfikowanego pliku modelu bez pobrania; nie oznacza to wyłączenia
całej sieci w systemie.
W tym małym zestawie top 1: **4/6**, top 3: **5/6**; nie jest to ogólny benchmark jakości.
Zapytanie o wyjazd za granicę nie znalazło właściwego fragmentu w pierwszej trójce.

26 kontroli sprawdza m.in. cosinus, pusty tekst, uszkodzony import modelu, zachowanie
kolejności dokumentów i wartości wektorów, odrzucenie niezgodnego modelu/wymiaru,
uszkodzenia tekstów/wektorów, uciętego pakietu i zgodność dołączonej bazy z corpus.json.
Parametr `--strict-quality` narzuca top 1 dla wszystkich pytań; bez niego test raportuje jakość,
ale błąd pobrania, obliczeń lub wektorów zawsze przerywa uruchomienie.
Poprzednią wersję użytkownik uruchomił na Androidzie: zgłosił działający, szybki wyszukiwacz
i powolne indeksowanie materiałów. W wersji 0.2 to indeksowanie przeniesiono na PC.
Nowy APK wymaga sprawdzenia po aktualizacji na fizycznym telefonie.
Wersja 0.5: kompilacje Windows i Android zakończone. Testy logiki: 18/18;
sprawdzają też zachowanie pól korpusu, datę pakietu, odrębność wyniku od katalogu
oraz brak fikcyjnego źródła, daty i embeddingu w przykładach lokalnych.
Jakość prawdziwego modelu bez zmian. W UI Windows sprawdzono 12 materiałów,
wszystkie pola szczegółów, ponowne wybranie tego samego wiersza i podwójne kliknięcie.
Dodanie odświeża listę do 13 wpisów i pokazuje nowy przykład na początku; jego
szczegóły prawidłowo sygnalizują brak oficjalnego źródła. Uruchomienie modelu: 1,3 s,
pytanie o sekretariat: 285 ms, poprawny pierwszy wynik i trzy pozycje z ocenami.
Zrzuty do karty pracy pochodzą z działającej aplikacji Windows.
W wydaniu Android sprawdzono częściowy trimming i zachowanie QueryProperty oraz
settera Material w wynikowej bibliotece; podpis APK jest prawidłowy.
Nie zastępuje to uruchomienia APK:
nawigacja i systemowy przycisk Back na fizycznym telefonie pozostają do sprawdzenia.

Dokumentacja użytych mechanizmów:
[CollectionView i wybór](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/collectionview/selection?view=net-maui-10.0),
[Shell i przekazywanie obiektu](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/shell/navigation?view=net-maui-10.0).

L06 dodaje osiem testów z prawdziwym plikiem SQLite: inicjalizacja równoległa,
insert/update/delete, ponowne otwarcie, pusty katalog, niepowtarzalne numery
i filtrowanie usuniętych wyników. Testy bazy nie wymagają modelu ani telefonu.

Weryfikacja L06 (16.11.2026): 26/26 kontroli, Windows x64 i Android ARM64 Release.
W Windows: 12 → Dodaj → 13 → zamknięcie X i nowy start → nadal 13; Anuluj zachowuje
wpis, Usuń wraca do listy 12; kolejny start nadal pokazuje 12. Gemma: start 2,3 s,
sekretariat pierwszy z trzech wyników, 270 ms. Powrót ze szczegółów i zmiana kart
zachowują ranking i model. AppInfo: 0.7.0.7. Sześć pytań kontrolnych bez pobierania
modelu: top1 4/6, top3 5/6. Podpis APK v2/v3 poprawny, versionCode 7, versionName 0.7.
Nie wykonano nowego testu na fizycznym telefonie.
