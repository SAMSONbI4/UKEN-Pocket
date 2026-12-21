# Development workflow

Keep updates small enough to explain, review and test. `main` is the working baseline;
feature work belongs on a short-lived `mykola/<topic>` branch.

## Make an update

1. Open an issue for a feature or bug with an observable result. Small typo fixes do not need one.
2. Start from current `main`:

   ```powershell
   git switch main
   git pull --ff-only
   git switch -c mykola/material-search-improvement
   ```

3. Implement one coherent change and run the relevant checks below.
4. Update `CHANGELOG.md` under **Unreleased** for user-visible changes.
5. Commit with a concrete subject, for example:
   `feat: show a message when no material matches`, `fix: preserve the selected query`,
   `docs: explain Android model import`, or `chore: update build tooling`.
6. Push the branch and open a pull request to `main`. Explain the result and validation;
   link its issue with `Closes #<number>` when it is actually complete.
7. Inspect the diff and checks, then merge. Use squash for routine feature branches;
   the initial import uses a merge commit to retain the real coursework history.

## Local checks

The SDK is selected by `global.json`; do not downgrade the application to .NET 9.
Commands run from the repository root in PowerShell.

```powershell
./build.ps1 -Target Unit
git diff --check
```

`Unit` runs 37 executable checks without the 165 MB model. A failure returns a nonzero
exit code. It is a console check runner, not a `dotnet test` project.

For app changes, build the affected platforms:

```powershell
./build.ps1 -Target Windows
./build.ps1 -Target Android -AndroidSdk 'C:/path/to/Android/Sdk' -JavaSdk 'C:/path/to/jdk-21'
```

For model, encoder, corpus or ranking changes:

```powershell
./build.ps1 -Target Prepare
./build.ps1 -Target Check
```

`Check` downloads the supported model if needed and reports top-1/top-3 quality on
six questions. The normal run fails on runtime/integrity errors, not on imperfect
ranking. Do not present a successful run as perfect search accuracy. The optional
`--strict-quality` argument to `UkenSearch.Check` requires every expected top-1 hit.

For UI changes, record platform and version while checking: catalog → details →
back → same item again → add and edit a note → search → details → switch tabs and return.
For location changes, deny access and save a typed place. Then allow access, save
coordinates and reopen the app. Record whether the device was an emulator or a phone.

## CI and build artifacts

- **CI** runs logic checks on pull requests and pushes to `main` without downloading a model.
- **Build apps** can be started manually from Actions to compile Windows and Android
  from a clean runner. Artifacts are kept for seven days. It does not publish a release.
- CI Android artifacts use an ephemeral developer key and may not update an APK signed
  on another machine. Keep the existing local signing key for repeatable phone updates;
  never commit a keystore or its password.
- Actions are pinned to full commit hashes. Dependabot proposes monthly updates;
  inspect and test them before merging. No automatic merges are configured.

## Release a version

1. Merge the intended change and confirm CI is green. Build and exercise the app.
2. For app changes, increment `ApplicationDisplayVersion` and `ApplicationVersion` in
   `UkenSearch.App.csproj`. Move Unreleased notes into a dated changelog section.
3. After changing the Windows version, use a clean build. If the last restore was Android,
   restore the Windows target before cleaning it. Verify the About screen displays the new version.
4. Create an annotated tag such as `v0.6.0` on the tested `main` commit and push that tag.
   Never move a published tag; use a new version for a correction.
5. Create a GitHub prerelease while the app remains a prototype. Describe features,
   validation and limitations. Attach the complete Windows ZIP, signed APK and SHA256 sums.
   Include `LICENSE` and `THIRD_PARTY_NOTICES.txt` alongside distributed binaries.
6. Keep the model separate. Release files and source must not contain `.tools`, local
   signing keys, credentials, worksheets or unrelated workspace files.

## Coursework and scope

The Polish technical notes are in `docs/PROJECT_NOTES.pl.md`. `package-lab.ps1 -List N`
creates a local coursework ZIP with Git after a clean commit. Filled worksheets,
submission ZIPs, local evidence and assistant memory stay ignored. Existing submitted
archives are historical snapshots; do not silently replace them when publishing to GitHub.

Preserve the shared search core, PC-prepared document vectors and on-device query
encoding. Any server, ingestion or database work should start with a specific issue.
