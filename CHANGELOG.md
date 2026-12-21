# Changelog

User-visible changes are recorded here. Prototype versions use `0.x`; Git tags use
`v<major>.<minor>.<patch>`. Older coursework commits remain in the repository history.

## Unreleased

No application changes yet.

## 0.9.0 — 2026-12-21

### Added

- Personal notes can store a typed place or coordinates from a single foreground location request.
- The form explains how to continue after denial or an unavailable location. Users can save without a place.
- The catalog and details display saved places. Four SQLite checks cover migration, reopening, replacement and removal.

### Fixed

- Shortened the Android delete button label to fit narrow screens.

### Known limits

- Location was tested with simulated coordinates on an Android emulator. A physical phone test is pending.
- The coursework SQLite version still triggers the advisory documented in README.

## 0.8.0 — 2026-11-29

### Added

- A transient MVVM form for creating and editing local student notes, replacing the sample-add button.
- Entry, Editor, Picker and nullable DatePicker controls with inline validation and Save CanExecute.
- Study year and note date columns; existing SQLite rows survive the additive schema upgrade.
- Seven checks for form rules, protected corpus identities, migration and edited values after reopening.

### Changed

- Editing preserves the row's primary key, textual ID and number, then returns to the refreshed list.
- Cancel preserves the details object; returning without a Shell parameter keeps the existing material.
- Prepared UKEN passages remain read-only for editing; local notes have no invented embedding or source.

### Known limitations

- The pinned SQLite dependency still reports the advisory documented in README.
- Android builds require a physical-phone smoke test; notes are not included in Gemma search.

## 0.7.0 — 2026-11-16

### Added

- SQLite catalog service injected into the list and details ViewModels.
- Persistent local examples, deletion confirmation and automatic refresh on appearing.
- Eight database checks covering concurrent initialization, insert/update/delete, reopen,
  empty catalogs, example numbering and filtering deleted search results.

### Preserved

- .NET 10, local Gemma encoder, PC-prepared vectors and search state during navigation.
- Stable corpus IDs, separate from the new integer SQLite primary key.

### Known limitations

- The lab's pinned SQLite native dependency reports NU1903; see README for the advisory.
- Added examples are not embedded. Live ingestion and automatic corpus merging remain future work.
- Android compiles; persistence on a physical phone still needs a smoke test.

## 0.6.0 — 2026-11-10

### Changed

- Moved catalog, detail navigation, back and source-link actions into generated MVVM commands.
- Adopted CommunityToolkit.Mvvm 8.4.2 with dependency-injected list and detail ViewModels.
- Made the material counter an observable property that tracks additions and search results.
- Reduced both page code-behind files to constructors; details receive the full object through IQueryAttributable.

### Preserved

- .NET 10, local EmbeddingGemma search and the unchanged PC-prepared knowledge package.
- Search state, repeated material opening, local examples and scroll-to-item behavior.

### Known limitations

- Android compilation is checked; this version still needs a physical-device smoke test.
- The existing static-corpus and search-quality limitations remain.

## 0.5.0 — 2026-11-09

### Added

- Twelve-item material catalog with typed CollectionView bindings.
- Material model with category, snapshot date and optional search score.
- Complete material details passed as a Shell navigation object.
- Temporary local examples with automatic list updates.
- Checks for UI catalog integrity, result identity and example isolation; 18 logic checks total.
- GitHub project documentation, contribution workflow, issue/PR templates and CI configuration.

### Preserved

- Local EmbeddingGemma search and the existing prepared knowledge package.
- Search state across navigation and tab changes; repeated item selection.
- .NET 10 and Windows/Android targets.

### Known limitations

- Twelve static summaries; no live updates or unrelated-question rejection.
- New Android navigation still needs physical-device testing.

## 0.4.0 — 2026-11-09

- Added Shell navigation, Search/About tabs and a details page.
- Preserved query, results and loaded model across page changes.
- Added a navigation guard and verified partial trimming for QueryProperty.

## 0.3.0 — 2026-11-05

- Added shared colors/styles, a local illustration and the main page layout.
- Established the coursework Git history and project description.

Earlier prototype work introduced local C# inference and moved document embedding
preparation to the PC. It predates the first recorded coursework commit and is not
represented as fabricated historical releases.
