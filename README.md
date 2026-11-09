# UKEN Search — prototyp lokalnego wyszukiwania

Autor: **Mykola Pozniakov**, nr albumu **180078**, grupa **3**.
Kontakt uczelniany: s180078@student.uken.krakow.pl.

Wersja 0.4 aplikacji w C#/.NET MAUI dla Windows x64 i Android ARM64.
PC przygotowuje bazę: teksty UKEN, źródła i wektory EmbeddingGemma 2 **Text 270M**.
Plik `knowledge.uken` jest dołączany do APK i aplikacji Windows podczas kompilacji.
Urządzenie wczytuje gotową bazę; model na urządzeniu oblicza tylko wektor pytania.
Wspólny kod wyszukiwania znajduje się w `src/UkenSearch.Core`.

## Opis projektu na zajęcia

**UKEN Search** jest aplikacją dla studentów UKEN szukających informacji organizacyjnych
w materiałach uczelni. Zwraca odpowiednie fragmenty i linki do źródeł. Poniżej
znajdują się opis projektu i projekt danych do listy kontrolnej 2.

Podstawową rzeczą w aplikacji jest **materiał uczelni**. Projekt jego danych obejmuje
sześć pól w trzech rodzajach: tekst, data i wybór z listy.

| Pole | Typ C# | Znaczenie | Stan |
| --- | --- | --- | --- |
| `Id` | `string` | Stały identyfikator fragmentu | Istnieje w `SourceFragment` |
| `Title` | `string` | Tytuł materiału | Istnieje |
| `Text` | `string` | Treść informacji | Istnieje |
| `SourceUrl` | `string` | Adres oficjalnego źródła | Istnieje |
| `VerifiedOn` | `DateTime` | Data sprawdzenia źródła | Planowane pole materiału; obecnie jest wspólna data pakietu |
| `Category` | `MaterialCategory` (`enum`) | Wybór, np. Opłaty, Dokumenty, Kontakty, Mobilność | Planowane |

Tabela opisuje kierunek rozwoju danych wymagany w README na liście 2. Dodanie jej
nie zmienia obecnego formatu `knowledge.uken` ani nie oznacza implementacji dwóch nowych pól.

## Strona główna i lista 2

Główny `Grid` w `MainPage.xaml` ma wiersze `Auto,*,Auto`: nagłówek, przewijaną
treść i stałe przyciski. Przykładowa karta w `Border` pokazuje sekretariat, adres,
telefon i źródło, także przed załadowaniem modelu. Wyniki wyszukiwania są osobnymi kartami.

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

## Nawigacja i lista 3

`App.CreateWindow` uruchamia `AppShell`. Dwie karty to **Szukaj** (zachowana
MainPage) i **O aplikacji** (AboutPage). Każda ma tytuł, trasę i lokalną ikonę SVG.
AboutPage pokazuje wersję z AppInfo, autora i cel aplikacji w stylach z listy 2.

Po wyszukaniu kliknij **Szczegóły** na dowolnym wyniku. Trasa
`MaterialDetailsPage?id=10` otwiera materiał numer 10. `[QueryProperty]` przekazuje
`id` do właściwości `MaterialNumber`; nazwa nie koliduje z odziedziczonym `Element.Id`.
W szczegółach są numer, tytuł, zapisany tekst, źródło i **Wróć**. Powrót używa
`GoToAsync("..")`. Trasę szczegółów rejestrujemy w C#; trasy kart są w AppShell.xaml.

MaterialCatalog przypisuje numery według kolejności bieżącego corpus.json: np.
sekretariat = 10, mobilność = 12. Numer nie zależy od miejsca w rankingu.
Istniejące tekstowe identyfikatory i knowledge.uken nie zmieniają się. Numery służą
nawigacji w tej wersji bazy; nie są trwałymi identyfikatorami między aktualizacjami.
Nieprawidłowy numer daje komunikat z możliwością powrotu. Wspólna blokada zapobiega
otwarciu kilku stron po szybkich dotknięciach różnych wyników.

Shell zachowuje stronę Szukaj wraz z pytaniem, wynikami i instancją modelu.
Pozostałe strony nie tworzą SemanticSearch. Dla używanego przez L03 QueryProperty
ustawiono częściowy trimming (`TrimMode=partial`), bez NativeAOT.

Przykład pokazu: uruchom model → wyszukaj sekretariat → otwórz pierwszy wynik
(numer 10) → Wróć → otwórz drugi wynik (numer 12) → Wróć → O aplikacji → Szukaj.
Pytanie i wyniki powinny zostać na ekranie bez ponownego uruchomienia modelu.
ZIP na listę 3: `./package-lab.ps1 -List 3`. Wynik: `submission/180078_lista3.zip`.
Do Teams / Lista kontrolna 3 dołącz osobno `180078_lista3.docx` z prawdziwymi zrzutami.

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
4. Zobacz trzy fragmenty, źródła, podobieństwo cosinusowe i czas wyszukiwania.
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
Wersja 0.4 ma wyższy numer pakietu i ten sam identyfikator/podpis developerski co 0.3;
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

Nie ma jeszcze SQLite, parsowania BIP/PDF, odpytywania USOS ani aktualizacji stron.
Baza wiedzy jest pojedynczym plikiem binarnym, a nie relacyjną bazą SQLite.
Gotowe wektory dokumentów są odczytywane z pakietu przy uruchomieniu i przechowywane w RAM.
Rozmiar pobrania nie jest rozmiarem pamięci operacyjnej; zużycie RAM zależy od urządzenia i runtime.

Wyniki zawsze zawierają trzy najbliższe fragmenty, nawet dla pytania spoza bazy.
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

17 kontroli sprawdza m.in. cosinus, pusty tekst, uszkodzony import modelu, zachowanie
kolejności dokumentów i wartości wektorów, odrzucenie niezgodnego modelu/wymiaru,
uszkodzenia tekstów/wektorów, uciętego pakietu i zgodność dołączonej bazy z corpus.json.
Parametr `--strict-quality` narzuca top 1 dla wszystkich pytań; bez niego test raportuje jakość,
ale błąd pobrania, obliczeń lub wektorów zawsze przerywa uruchomienie.
Poprzednią wersję użytkownik uruchomił na Androidzie: zgłosił działający, szybki wyszukiwacz
i powolne indeksowanie materiałów. W wersji 0.2 to indeksowanie przeniesiono na PC.
Nowy APK wymaga sprawdzenia po aktualizacji na fizycznym telefonie.
Wersja 0.4: kompilacje Windows i Android zakończone, podpis APK zweryfikowany.
Testy logiki: 17/17; dodatkowe kontrole obejmują mapowanie numerów materiałów,
nieprawidłowe parametry i rozróżnienie dwóch materiałów. Jakość modelu bez zmian.
W interfejsie Windows sprawdzono wyszukiwanie, szczegóły materiałów 12 i 11,
powrót po każdym przejściu, ochronę przed podwójnym otwarciem oraz kartę O aplikacji.
Pytanie, wyniki i gotowy model pozostały dostępne po powrocie i zmianie karty.
Powtórzone pytanie korzystało z pamięci podręcznej; jego czas nie jest pomiarem
nowej inferencji. Zrzuty do karty pracy pochodzą z działającej aplikacji Windows.
W wydaniu Android sprawdzono częściowy trimming i zachowanie QueryProperty oraz
settera MaterialNumber w wynikowej bibliotece. Nie zastępuje to uruchomienia APK:
nawigacja i systemowy przycisk Back na fizycznym telefonie pozostają do sprawdzenia.
