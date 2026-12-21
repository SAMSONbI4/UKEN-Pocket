# Architecture

UKEN Pocket is a local retrieval application. It returns stored passages and their
sources. It does not generate an answer or call a hosted AI API.

## Data preparation on a PC

`corpus.json` contains twelve manually prepared Polish summaries and their source URLs.
`Corpus.SnapshotDate` records their snapshot date. `UkenSearch.Prepare` uses the same
`EncoderSettings` as the client to encode document text and title, then writes
`knowledge.uken` atomically through a temporary file and verifies it before replacement.

The package stores texts, source metadata and 768D float32 vectors. Its manifest
contains format/version identifiers and hashes of the model, encoder configuration,
corpus and vectors. `KnowledgePackage` rejects incompatible or corrupt input.
The package is an embedded resource shared by Windows and Android.

## Querying on the device

`SemanticSearch.InitializeAsync` validates the model and loads the prepared package.
`SearchAsync` encodes only the question, compares its vector against the document
vectors using cosine similarity, and returns a requested number of ranked hits (three by default). Model operations are
serialized; repeated questions may be cached. Similarity is not a probability.

`ModelFile` owns the supported model revision, byte count and SHA256. Download and
file import validate a temporary file before replacing an existing valid model.
Cancellation and failed validation must not corrupt the previous installation.

## Presentation

`App → AppShell → Szukaj / O aplikacji`. A selected item opens `MaterialDetailsPage`.
`SearchViewModel` owns the search state and `ObservableCollection<Material>`.
CommunityToolkit.Mvvm 8.4.2 generates observable properties and relay commands.
The visible material count follows collection changes, including search results
and local examples. DI registers the list page and its ViewModel as singletons,
so the model instance survives navigation, back actions and tab changes.

`MaterialCatalog` adds UI metadata to the stored fragments. Material numbers reflect
the order in the current corpus, not rank or a stable identifier across future packages.
Textual IDs remain the identifiers. Search results carry an optional similarity;
the ordinary catalog does not. Saved classroom examples have no official source,
verified date or embedding and are excluded from semantic search.

A card's tap command sends the whole Material through `ShellNavigationQueryParameters`.
`MaterialDetailsViewModel` receives it via `IQueryAttributable` and assigns its
generated `Material` property. The detail page and ViewModel are transient services.
The main page also calls `LoadCommand` from `OnAppearing`; the details code-behind
contains only its injected constructor. Back, deletion and source-link actions are
asynchronous relay commands. Repeated taps are
guarded; there is no selected-row state to reset.

`CollectionViewScroll` handles the view-only scroll operation requested by the list
ViewModel after Add, Show All or Search. The ViewModel holds no control reference.
Initial loading keeps the query controls visible. The established partial trimming
configuration remains; NativeAOT is not enabled. Field-based observable properties
follow the coursework and produce the documented MVVMTK0045 Windows warning.

## Local catalog persistence

`MaterialDatabase` is a DI singleton holding one lazily initialized `SQLiteAsyncConnection`.
`materials.db3` lives in `FileSystem.AppDataDirectory`. An initialization gate and
transaction prevent duplicate seeding; `PRAGMA user_version = 1` records completion,
so a deliberately emptied catalog stays empty. All CRUD operations are awaited.

`Material.DatabaseId` is an auto-increment integer primary key. The existing string
`Id` remains a unique corpus key, keeping prepared vector identities unchanged.
Similarity and display-only properties have `[Ignore]`. Save inserts a fresh object
when DatabaseId is zero and updates otherwise. Example numbers use SQLite's sequence
so deleting the last example cannot reuse its ID on the next add.

The list starts empty and loads from the service on appearing. Its cached ranking,
query and encoder survive navigation. For the small twelve-fragment snapshot the
app requests the full ranking, joins it to saved rows by `Id`, and takes the first
three active sources. This preserves SQLite identities on result cards and refills
the ranking after deletion without encoding the question again. Added local examples
have no prepared vectors and never enter the semantic ranking.

Delete first uses `DisplayAlertAsync`. Cancel leaves the database untouched; confirm
deletes through the service and navigates back. `OnAppearing` reloads the current view.
The vector package is immutable and separate from this editable local catalog.
SQLite-net adds missing columns on open, including StudyYear and NoteDate from L07
and nullable Place from L08. Existing notes keep their identities and start with no place.
Automatic merging with a future corpus release is not implemented.

## Note form

`MaterialFormPage` and `MaterialFormViewModel` are transient services on a registered
Shell route. Add opens an empty form; Edit passes the existing Material. The form
copies its fields and retains DatabaseId, Id and Number privately, so Cancel cannot
mutate the displayed object. Save inserts at ID zero or updates the same row, then
returns one level for Add or two levels for Edit. The list reloads on appearing.

Entry, Editor, Picker and DatePicker bind to observable fields. StudyYearText stays
a string until validation passes, and NoteDate is nullable for .NET 10. The ViewModel
calls the shared pure MaterialFormRules after each field change and notifies the
Save command. Required fields, length limits, allowed categories and integer range
1–6 produce messages beside the relevant controls. SQLite/network errors stay on
the form. A saved identity is retained even if subsequent navigation fails.

Corpus IDs are recognized by MaterialCatalog.IsIndexed. These prepared passages
cannot be edited through the form; new and legacy local notes can. Notes have an
independent NoteDate, not an invented source verification date, and no search vector.
The existing knowledge package and ranking implementation are unchanged.

## Optional location

`LocateCommand` checks `LocationWhenInUse` only after a tap. Android declares
coarse and fine location and treats location hardware as optional. Windows declares
the location capability. The form requests one reading with a 15-second timeout.
Leaving the form cancels the request. Save waits until the request finishes.

Coordinates use invariant decimal points and five fractional digits. The same
field accepts a manually entered place. A failed request leaves the previous
value intact. Only Save writes the trimmed value to SQLite, using null for a
blank field. The list and details hide empty places. Coordinates never enter
the embedding pipeline.

## Boundaries

| Component | Depends on | Does not own |
| --- | --- | --- |
| App | Core, MAUI | Document embedding preparation |
| Core | Encoder library, prepared data | Pages, navigation or platform UI |
| Prepare | Core | A server or background client updater |
| Check | Core, linked material mapping and SQLite service | Physical-device verification |

There is no live scraper, USOS client or remote update service.
The package can later be delivered over HTTPS, but a verified download/swap mechanism
and its version policy must be implemented before claiming automatic updates.

## Baseline

Version 0.9 runs on Windows x64 and Android ARM64 with .NET 10 MAUI. The twelve
fragments from 2026-10-25 take 41,194 bytes. Thirty-seven logic checks pass. The small
model evaluation reports top1 4/6 and top3 5/6; no rejection threshold is implemented.

The encoder is the third-party `SentenceTransformers.EmbeddingGemma2` C# package,
not an official Google C# SDK. Model and dependency attribution remain in
[`THIRD_PARTY_NOTICES.txt`](../THIRD_PARTY_NOTICES.txt).
