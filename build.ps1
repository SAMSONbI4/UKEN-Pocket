param(
    [ValidateSet('Windows','Android','Prepare','Check','Unit')][string]$Target = 'Windows',
    [switch]$ForcePrepare,
    [string]$AndroidSdk = "$env:LOCALAPPDATA/Android/Sdk",
    [string]$JavaSdk = 'C:/Program Files/Java/jdk-21'
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.tools/cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.tools/packages'
if (!$PSBoundParameters.ContainsKey('AndroidSdk') -and (Test-Path -LiteralPath "$PSScriptRoot/.tools/android-sdk/platforms/android-36")) {
    $AndroidSdk = Join-Path $PSScriptRoot '.tools/android-sdk'
}
$dotnetExe = Join-Path $PSScriptRoot '.tools/dotnet/dotnet.exe'
if (!(Test-Path -LiteralPath $dotnetExe)) { $dotnetExe = 'dotnet' }
if ($Target -in @('Windows','Android','Prepare','Check')) {
    $prepareArgs = @('run','--project','src/UkenSearch.Prepare','-c','Release','--')
    if ($ForcePrepare) { $prepareArgs += '--force' }
    & $dotnetExe @prepareArgs
    if ($LASTEXITCODE -ne 0) { throw "Knowledge preparation failed with exit code $LASTEXITCODE" }
}
switch ($Target) {
    'Windows' {
        & $dotnetExe publish src/UkenSearch.App/UkenSearch.App.csproj -f net10.0-windows10.0.19041.0 -p:UkenBuildTarget=Windows -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -o artifacts/windows
    }
    'Android' {
        & $dotnetExe publish src/UkenSearch.App/UkenSearch.App.csproj -f net10.0-android -p:UkenBuildTarget=Android -c Release -p:RuntimeIdentifier=android-arm64 "-p:AndroidSdkDirectory=$AndroidSdk" "-p:JavaSdkDirectory=$JavaSdk" -o artifacts/android
    }
    'Check' { & $dotnetExe run --project src/UkenSearch.Check -- .tools/models/embeddinggemma-2-text-270m.litertlm }
    'Unit' { & $dotnetExe run --project src/UkenSearch.Check -- --unit }
}
if ($LASTEXITCODE -ne 0) { throw "Build/check failed with exit code $LASTEXITCODE" }
