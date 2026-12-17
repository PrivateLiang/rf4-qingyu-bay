#Requires -Version 7.2
# Build a fresh, local-only Hub preview from pinned community sources.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$Interop,
    [Parameter(Mandatory)][string]$Package,
    [string]$Python = 'python',
    [string]$GoExe
)
$ErrorActionPreference = 'Stop'
if (!$IsWindows -or ![Environment]::Is64BitProcess) { throw 'Requires Windows x64.' }
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$Interop = (Resolve-Path -LiteralPath $Interop).Path
$Package = (Resolve-Path -LiteralPath $Package).Path
$Python = (Get-Command -CommandType Application $Python | Select-Object -First 1).Source
if ($GoExe) { $GoExe = (Resolve-Path -LiteralPath $GoExe).Path }
if (Test-Path -LiteralPath $Output) { throw 'Choose a NEW folder outside the game, source and library.' }
if (!(Test-Path -LiteralPath (Join-Path $Interop 'Assembly-CSharp.dll') -PathType Leaf)) {
    throw 'Select the matching local BepInEx/interop directory.'
}
$sum = (Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash
if ($sum -ne 'd37fffb790501d45389679a891bfa5dc4b0a56926e3a81a3f3a03b374d8fa9b4') {
    throw 'Select the original fieldlab.qingyu-0.7.0.zip.'
}
& $Python -c 'import sys, pip; sys.exit(0 if sys.version_info[:2] == (3,11) and sys.maxsize > 2**32 else 1)'
if ($LASTEXITCODE) { throw 'Requires Python 3.11 x64 with pip.' }
if ('10.0.400' -notin ((dotnet --list-sdks) -replace ' .*$', '')) { throw 'Requires .NET SDK 10.0.400.' }

function Get-Source([string]$Repo, [string]$Sha) {
    $folder = Join-Path $Output $Repo
    git init --quiet $folder
    if ($LASTEXITCODE) { throw "Cannot create $Repo." }
    git -C $folder fetch --quiet --no-tags --depth=1 "https://github.com/OpenFisherCommunity/$Repo.git" $Sha
    if ($LASTEXITCODE -or (git -C $folder rev-parse FETCH_HEAD) -cne $Sha) { throw "Cannot fetch $Repo at $Sha." }
    git -C $folder -c core.autocrlf=false checkout --quiet --detach $Sha
    if ($LASTEXITCODE) { throw "Cannot check out $Repo." }
}

$ofcm = 'e1e706263caa40eddc878bf2f0e8061f48f6c7af'
[void](New-Item -ItemType Directory -Path $Output)
Get-Source 'RF4_HUB' '2a1ce8175747ff21aef0bfd918dd97b781939a92'
Get-Source 'OFCM' $ofcm

Push-Location -LiteralPath $Output
try {
    & ./RF4_HUB/scripts/build.ps1 -SkipChecks
    & ./OFCM/client/scripts/package.ps1 -Target Staging -ArtifactName LocalOnly -UnityInteropRoot $Interop -Python $Python
    $tool = Join-Path $Output 'RF4_HUB/Prepare'
    [void](New-Item -ItemType Directory -Path $tool)
    foreach ($file in 'Prepare.csproj', 'Program.cs') {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $tool
    }
    Copy-Item -LiteralPath 'RF4_HUB/dist/RF4-Hub' -Destination 'Hub' -Recurse
    Push-Location -LiteralPath $tool
    try {
        $extra = @()
        if ($GoExe) { $extra += $GoExe }
        dotnet run --project Prepare.csproj -c Release -- $Output $ofcm $Package @extra
        if ($LASTEXITCODE) { throw 'The preview is incomplete. See the error above.' }
    } finally { Pop-Location }
    Write-Host "Ready: $Output\Hub\RF4Hub.exe"
} finally { Pop-Location }
