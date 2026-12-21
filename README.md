<p align="center">
  <img src="src/UkenSearch.App/Resources/Images/uken_search.svg" alt="UKEN Pocket icon" width="96" />
</p>

# UKEN Pocket

**University information, available offline.**

A C# / .NET MAUI student project for searching UKEN materials by meaning.
EmbeddingGemma 2 runs locally on Windows and Android. Each result contains the
stored source text and a link to the university page.

[![CI](https://github.com/SAMSONbI4/UKEN-Pocket/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/SAMSONbI4/UKEN-Pocket/actions/workflows/ci.yml)
[Releases](https://github.com/SAMSONbI4/UKEN-Pocket/releases) ·
[Architecture](docs/ARCHITECTURE.md) ·
[Development](CONTRIBUTING.md) ·
[Changelog](CHANGELOG.md) ·
[Dokumentacja PL](docs/PROJECT_NOTES.pl.md)

## What works

- Browse twelve university materials without loading the model.
- Search in Polish using a local query embedding and cosine similarity.
- Read the complete material, source URL, category and snapshot date.
- Navigate between search, details and About while keeping the model loaded.
- Create and edit personal notes in SQLite. Add a meeting place by typing it or using the device location.
- Delete a material from details after confirmation; refresh the list and search results automatically.
- Load document vectors prepared on a PC; the phone only encodes the question.
- Download the model once or import it from a file, with size and SHA256 checks.

The prototype retrieves existing passages; it does not generate answers. It is an
independent student project, not an official UKEN application. The current Polish
UI and C# solution still use the earlier name **UKEN Search**.

## Preview

<p>
  <img src="docs/images/materials-windows.jpg" alt="Windows catalog with university materials" width="48%" />
  <img src="docs/images/details-windows.jpg" alt="Windows material details with source and date" width="48%" />
</p>

Actual Windows prototype screenshots. Android uses the same MAUI pages.

## Try it

Download the Windows ZIP or Android APK from a [release](https://github.com/SAMSONbI4/UKEN-Pocket/releases).

| Platform | Requirements | Start |
| --- | --- | --- |
| Windows | Windows 10 build 17763 or newer, x64 | Extract the entire ZIP, then run `UkenSearch.App.exe` |
| Android | Android 8 or newer, ARM64 | Install the developer-signed APK |

1. Browse the catalog, or select **Uruchom model** to enable semantic search.
2. First use downloads about 165 MB. Alternatively, **Wczytaj plik** imports the
   supported `embeddinggemma-2-text-270m.litertlm` file.
3. Ask, for example: `Gdzie jest biuro Instytutu Nauk Technicznych i jaki ma telefon?`
4. Select **Szukaj**, then open a result to inspect its text and source.

After the model is available, search works offline. Opening a source link still
requires internet. Model files are separate from Git and release downloads.

### Save a meeting place

In the current source build, choose **Dodaj notatkę**. Type a room or building in
**Miejsce** or tap **Użyj mojej lokalizacji** to request a single location reading.
If you decline, you can still type a place or leave it blank. Tap **Zapisz** to
store the note. The catalog and details show the saved place after restart.
This works without loading Gemma. No background location access is requested.

## How it works

```mermaid
flowchart LR
    A[UKEN summaries and source links] --> B[PC preparation tool]
    M[EmbeddingGemma 2] --> B
    B --> C[knowledge.uken: texts and document vectors]
    C --> D[Windows / Android app]
    Q[Student question] --> E[Local query embedding]
    M --> E
    E --> F[Cosine similarity and top 3]
    D --> F
    F --> G[Stored passages and source links]
```

The prepared package is **41,194 bytes**: twelve 768-dimensional float32 vectors
plus texts and metadata. The roughly 165 MB model is needed to encode questions.
Preparation and querying share the same encoder settings and package validation.

## Build from source

Use Windows and the .NET SDK version in [`global.json`](global.json), with MAUI
workloads. Android additionally needs Android SDK platform 36 and JDK 21.

```powershell
git clone https://github.com/SAMSONbI4/UKEN-Pocket.git
cd UKEN-Pocket
dotnet workload install maui-windows maui-android
./build.ps1 -Target Unit
./build.ps1 -Target Windows
./Start-Windows.bat
```

```powershell
./build.ps1 -Target Android -AndroidSdk 'C:/path/to/Android/Sdk' -JavaSdk 'C:/path/to/jdk-21'
```

The build reuses the committed knowledge package when its source and configuration
match. Editing the corpus requires PC preparation with `./build.ps1 -Target Prepare`.
See [development instructions](CONTRIBUTING.md) for model checks and the update workflow.

## Repository layout

| Project | Responsibility |
| --- | --- |
| `src/UkenSearch.App` | MAUI pages, MVVM commands, SQLite catalog and Shell navigation |
| `src/UkenSearch.Core` | Model loading, package validation, embeddings and ranking |
| `src/UkenSearch.Prepare` | PC-side document encoding and knowledge package creation |
| `src/UkenSearch.Check` | Executable logic checks and six-question model evaluation |

## Validation and current limits

- **37 logic checks** cover vector math, package integrity, model import, material mapping, form validation, SQLite persistence and upgrades from L06 and L07.
- Windows UI checks cover search, navigation, adding/editing notes, cancellation, deletion and restarting.
- Android emulator checks (API 37, x86_64) cover permission denial, manual entry, simulated coordinates and restart. Windows x64 and Android ARM64 Release builds pass locally. The ARM64 APK still needs testing on a phone.
- On the small six-question evaluation set: **top 1 = 4/6, top 3 = 5/6**. This is not a general quality benchmark.
- There are only twelve manually prepared summaries, with a **2026-10-25** snapshot.
- Search returns up to three nearest remaining source passages, including for unrelated questions. Similarity is not confidence.
- **Dodaj notatkę** opens a form with a title, text, category, study year (1–6) and note date. Invalid fields show messages and disable Save. Edit updates the existing SQLite row; Cancel leaves it unchanged.
- Notes are local and are not searched by Gemma. Prepared UKEN passages are read-only in the form so their text stays consistent with the bundled vectors.
- The lab pins `sqlite-net-pcl` 1.9.172 and `SQLitePCLRaw.bundle_green` 2.1.10. Their native SQLite dependency has [a known advisory](https://github.com/advisories/GHSA-2m69-gcr7-jv3q). The app accepts no SQL or database imports; update the native dependency before deployment beyond the coursework prototype.
- Live BIP/USOS ingestion, a server, iOS and macOS are not implemented.

Next work is tracked in [Issues](https://github.com/SAMSONbI4/UKEN-Pocket/issues).

## Model and credits

The model is [EmbeddingGemma 2 Text 270M](https://huggingface.co/litert-community/embeddinggemma-2-text-270m-litert-lm).
Inference uses Curiosity's [third-party C# implementation](https://github.com/curiosity-ai/sentence-transformers-sharp),
not an official Google C# SDK. The original model is loaded locally; no hosted AI API is used.

Author: **Mykola Pozniakov**. Developed with AI assistance; the implementation and
evaluation limits are documented above. Project code uses the [Apache-2.0 license](LICENSE)
selected for this repository. Dependency and model notices are in
[THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).
