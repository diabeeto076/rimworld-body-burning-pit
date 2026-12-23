# Compiles the mod into 1.7\Assemblies.
# Uses the game's own DLLs when the mod sits in RimWorld\Mods, otherwise the public reference package.
[CmdletBinding()]
param(
    [string]$GameDir
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter *.csproj | Select-Object -First 1
if (-not $project) { throw 'No .csproj found under Source.' }
$name = $project.BaseName

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $dotnet) { $dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
if (-not (Test-Path $dotnet)) { throw 'The .NET 10 SDK is not installed.' }

# Intermediate files stay out of the mod folder, so a Workshop upload never picks them up.
$obj = Join-Path ([IO.Path]::GetTempPath()) "rimworld-mod-build\$name"
$buildArgs = @('build', $project.FullName, '-c', 'Release', "-p:BaseIntermediateOutputPath=$obj/", "-p:MSBuildProjectExtensionsPath=$obj/")

if (-not $GameDir) { $GameDir = Split-Path -Parent (Split-Path -Parent $root) }
if (Test-Path (Join-Path $GameDir 'Waylith.dll')) {
    Write-Host "Building $name against the game in $GameDir"
    $buildArgs += "-p:StubDir=$GameDir"
} else {
    Write-Host "Building $name against the public reference package"
}

& $dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)." }
Write-Host "Built $root\1.7\Assemblies\$name.dll"
