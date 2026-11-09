param([string]$Album = '180078', [ValidateRange(2,99)][int]$List = 2)
$ErrorActionPreference = 'Stop'
if ($Album -notmatch '^\d+$') { throw 'Album must contain digits only.' }
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$gitArgs = @('-c', "safe.directory=$($root.Replace('\','/'))", '-C', $root)
$changes = & git @gitArgs status --porcelain
if ($LASTEXITCODE -ne 0) { throw 'Cannot read Git repository.' }
if ($changes) { throw 'Commit source changes before packaging.' }
$tracked = @(& git @gitArgs -c core.quotepath=false ls-files)
if ($LASTEXITCODE -ne 0) { throw 'Cannot list tracked files.' }
$gitFiles = Get-ChildItem -LiteralPath (Join-Path $root '.git') -File -Force -Recurse |
    Where-Object { $_.Name -notlike '*.lock' } |
    ForEach-Object { $_.FullName.Substring($root.Length + 1).Replace('\','/') }
$files = @($tracked) + @($gitFiles)
foreach ($relative in $files) {
    if ($relative -match '(^|/)(bin|obj|\.tools|\.vs|artifacts|submission|verification)(/|$)' -or
        $relative -match '\.litertlm$') { throw "Unexpected build/private file: $relative" }
    $absolute = [IO.Path]::GetFullPath((Join-Path $root $relative))
    if (!$absolute.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "File outside project: $relative"
    }
}
$destination = Join-Path $root 'submission'
[void][IO.Directory]::CreateDirectory($destination)
$output = Join-Path $destination ($Album + '_lista' + $List + '.zip')
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stream = [IO.File]::Open($output, [IO.FileMode]::Create)
$archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($relative in $files | Sort-Object -Unique) {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,
            (Join-Path $root $relative), ('UkenSearch/' + $relative),
            [IO.Compression.CompressionLevel]::Optimal)
    }
} finally { $archive.Dispose(); $stream.Dispose() }
Get-Item -LiteralPath $output | Select-Object FullName, Length
