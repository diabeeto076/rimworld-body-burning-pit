# Builds the mod and updates its Steam Workshop item with SteamCMD.
# SteamCMD asks for your password and Steam Guard code itself; this script never sees them.
#
#   powershell -ExecutionPolicy Bypass -File scripts\publish.ps1 -DryRun
#   powershell -ExecutionPolicy Bypass -File scripts\publish.ps1 -SteamUser NAME -ChangeNote "What changed"
#
# -New creates the Workshop item for a mod that has none, hidden from everyone but you.
[CmdletBinding()]
param(
    [string]$SteamUser = $env:STEAM_USER,
    [string]$ChangeNote,
    [string]$SteamCmd = $env:STEAMCMD,
    [switch]$SkipBuild,
    [switch]$New,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

[xml]$about = Get-Content (Join-Path $root 'About\About.xml') -Raw -Encoding UTF8
$title = $about.ModMetaData.name
$version = $about.ModMetaData.modVersion

$idFile = Join-Path $root 'About\PublishedFileId.txt'
if ($New) {
    if (Test-Path $idFile) { throw "$title already has a Workshop item. Leave out -New to update it." }
    $id = '0'
} else {
    if (-not (Test-Path $idFile)) {
        throw "$title is not on the Workshop yet. Run with -New to create it, or upload it once from the game (Mods menu)."
    }
    $id = (Get-Content $idFile -Raw).Trim()
    if ($id -notmatch '^\d+$') { throw "PublishedFileId.txt does not hold a Workshop ID: '$id'" }
}

if (-not $SkipBuild) { & (Join-Path $PSScriptRoot 'build.ps1') }

# Upload a clean copy: only what the game needs, without source code, git files or caches.
$work = Join-Path ([IO.Path]::GetTempPath()) ('rimworld-mod-publish\' + (Split-Path -Leaf $root))
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
$content = Join-Path $work 'content'
New-Item -ItemType Directory -Force $content | Out-Null
foreach ($item in 'About', '1.7', 'Defs', 'Textures', 'Languages', 'Patches', 'Sounds', 'LICENSE') {
    $path = Join-Path $root $item
    if (Test-Path $path) { Copy-Item $path $content -Recurse }
}

if ($New -and -not $ChangeNote) { $ChangeNote = "First upload, version $version" }
if (-not $ChangeNote) {
    if ($DryRun) { $ChangeNote = "Version $version" } else { $ChangeNote = Read-Host "Change note for version $version" }
}
if (-not $ChangeNote) { throw 'A change note is required.' }

function ConvertTo-Vdf([string]$value) { $value.Replace('\', '\\').Replace('"', '\"') }
# An update leaves title, description, picture and visibility as they are on Steam.
$first = ''
if ($New) {
    # A description written for Steam (BBCode) wins over the one the game shows.
    $steamText = Join-Path $root 'SteamDescription.txt'
    if (Test-Path $steamText) { $description = Get-Content $steamText -Raw -Encoding UTF8 } else { $description = $about.ModMetaData.description }
    $first = @"

    "title" "$(ConvertTo-Vdf $title)"
    "description" "$(ConvertTo-Vdf $description.Trim())"
    "previewfile" "$(ConvertTo-Vdf (Join-Path $root 'About\Preview.png'))"
    "visibility" "2"
"@
}
$vdf = Join-Path $work 'item.vdf'
$text = @"
"workshopitem"
{
    "appid" "294100"
    "publishedfileid" "$id"
    "contentfolder" "$(ConvertTo-Vdf $content)"
    "changenote" "$(ConvertTo-Vdf $ChangeNote)"$first
}
"@
[IO.File]::WriteAllText($vdf, $text, (New-Object Text.UTF8Encoding $false))

$files = @(Get-ChildItem $content -Recurse -File)
Write-Host ("{0} {1}: {2} files ({3:N1} MB) for Workshop item {4}" -f $title, $version, $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB), $id)
if ($DryRun) {
    Write-Host "Dry run, nothing uploaded. Prepared in $work"
    Write-Host $text
    return
}

if (-not $SteamCmd) { $SteamCmd = (Get-Command steamcmd -ErrorAction SilentlyContinue).Source }
if (-not $SteamCmd) { $SteamCmd = 'C:\steamcmd\steamcmd.exe' }
if (-not (Test-Path $SteamCmd)) {
    throw 'SteamCMD not found. Get it from https://developer.valvesoftware.com/wiki/SteamCMD, unzip to C:\steamcmd, or pass -SteamCmd.'
}
if (-not $SteamUser) { $SteamUser = Read-Host 'Steam account name (the one you sign in with)' }

if ($New) { $question = "Create a new PRIVATE Workshop item for $title ? Type yes" }
else { $question = "Upload to https://steamcommunity.com/sharedfiles/filedetails/?id=$id ? Type yes" }
if ((Read-Host $question) -ne 'yes') {
    Write-Host 'Cancelled.'
    return
}
& $SteamCmd +login $SteamUser +workshop_build_item $vdf +quit
$exit = $LASTEXITCODE
if ($New) {
    # SteamCMD writes the new ID into the .vdf. Keep it even after a failure, so a retry does not make a second item.
    $made = [regex]::Match((Get-Content $vdf -Raw), '"publishedfileid"\s+"([1-9]\d*)"').Groups[1].Value
    if ($made) {
        [IO.File]::WriteAllText($idFile, $made)
        Write-Host "Created https://steamcommunity.com/sharedfiles/filedetails/?id=$made (private)"
    }
}
$LASTEXITCODE = $exit
if ($LASTEXITCODE -ne 0) { throw "SteamCMD failed (exit $LASTEXITCODE). Check its messages above." }
Write-Host 'Done. Check the change notes on the Workshop page.'
