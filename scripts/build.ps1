param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",

    [switch]$CoreOnly,

    [switch]$RunTests
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"

$msbuild = $null
if (Test-Path $vswhere) {
    $msbuild = & $vswhere -all -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
}

if (-not $msbuild) {
    $command = Get-Command msbuild -ErrorAction SilentlyContinue
    if ($command) {
        $msbuild = $command.Source
    }
}

if (-not $msbuild) {
    throw "MSBuild was not found. Install Visual Studio or Build Tools with the MSBuild component."
}

if ($CoreOnly) {
    $project = Join-Path $root "tests\WireMarker.Core.Tests\WireMarker.Core.Tests.csproj"
    & $msbuild $project /nologo /m /p:Configuration=$Configuration /v:minimal
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    if ($RunTests) {
        $exe = Join-Path $root "tests\WireMarker.Core.Tests\bin\$Configuration\WireMarker.Core.Tests.exe"
        & $exe
        exit $LASTEXITCODE
    }

    exit 0
}

$solution = Join-Path $root "WireMarker.sln"
& $msbuild $solution /nologo /m /p:Configuration=$Configuration /v:minimal
exit $LASTEXITCODE
