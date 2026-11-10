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
vectors using cosine similarity, and returns the top three. Model operations are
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
the ordinary catalog does not. Temporary classroom examples have no official source,
verified date or embedding and are excluded from semantic search.

A card's tap command sends the whole Material through `ShellNavigationQueryParameters`.
`MaterialDetailsViewModel` receives it via `IQueryAttributable` and assigns its
generated `Material` property. The detail page and ViewModel are transient services.
Both pages' code-behind contains only a constructor accepting the ViewModel.
Back and source-link actions are asynchronous relay commands. Repeated taps are
guarded; there is no selected-row state to reset.

`CollectionViewScroll` handles the view-only scroll operation requested by the list
ViewModel after Add, Show All or Search. The ViewModel holds no control reference.
Initial loading keeps the query controls visible. The established partial trimming
configuration remains; NativeAOT is not enabled. Field-based observable properties
follow the coursework and produce the documented MVVMTK0045 Windows warning.

## Boundaries

| Component | Depends on | Does not own |
| --- | --- | --- |
| App | Core, MAUI | Document embedding preparation |
| Core | Encoder library, prepared data | Pages, navigation or platform UI |
| Prepare | Core | A server or background client updater |
| Check | Core and linked material mapping | Physical-device verification |

There is no SQLite database, live scraper, USOS client or remote update service.
The package can later be delivered over HTTPS, but a verified download/swap mechanism
and its version policy must be implemented before claiming automatic updates.

## Baseline

Version 0.6: Windows x64 and Android ARM64, .NET 10 MAUI. Twelve fragments from the
2026-10-25 snapshot; package size 41,194 bytes. Eighteen logic checks pass. The small
model evaluation reports top1 4/6 and top3 5/6; no rejection threshold is implemented.

The encoder is the third-party `SentenceTransformers.EmbeddingGemma2` C# package,
not an official Google C# SDK. Model and dependency attribution remain in
[`THIRD_PARTY_NOTICES.txt`](../THIRD_PARTY_NOTICES.txt).
