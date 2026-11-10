# Changelog

User-visible changes are recorded here. Prototype versions use `0.x`; Git tags use
`v<major>.<minor>.<patch>`. Older coursework commits remain in the repository history.

## Unreleased

No application changes yet.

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
