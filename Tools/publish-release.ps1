<#
Packages Builds/Windows, checks that the packaged game starts, and publishes it as a GitHub prerelease.

    powershell -ExecutionPolicy Bypass -File Tools\publish-release.ps1 -Tag M002

Before running: build with Tools/build.sh, commit and push the milestone, and write Docs/<Tag>_RELEASE.md (release notes).
-Commit       milestone commit to tag (default: HEAD)
-PackageOnly  package and test, publish nothing
Re-running for an existing release replaces its ZIP and notes; the tag stays where it is.
The download link in README.md is updated; commit that change afterwards.
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^M\d{3}(\.\d+)?$')][string]$Tag,
    [string]$Commit = 'HEAD',
    [switch]$PackageOnly
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo
function Assert-Exit([string]$what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)" } }

$build = Join-Path $repo 'Builds\Windows'
$notes = Join-Path $repo "Docs\${Tag}_RELEASE.md"
$name = "ArchitectsUnity-$Tag-Windows-x64"
$output = Join-Path $repo 'Builds\Release'
$zip = Join-Path $output "$name.zip"
$content = 'Assets', 'Packages', 'ProjectSettings'

# --- The build must match the milestone commit --------------------------------
$sha = git rev-parse --verify "$Commit^{commit}"; Assert-Exit 'Resolving the commit'
if (-not (Test-Path "$build\TheArchitects.exe")) { throw 'No build found. Run Tools/build.sh first.' }
if (-not (Test-Path $notes)) { throw "Release notes are missing: $notes" }
git diff --quiet $sha -- $content
if ($LASTEXITCODE -ne 0) { throw "Game content in the working tree differs from $sha. Check out that commit and rebuild." }
$changed = [long](git log -1 --format=%ct $sha -- $content)
# Builds are incremental, so the newest file tells when the build ran.
$newest = Get-ChildItem "$build\TheArchitects_Data" -Recurse -File | Sort-Object LastWriteTimeUtc | Select-Object -Last 1
if (([DateTimeOffset]$newest.LastWriteTimeUtc).ToUnixTimeSeconds() -lt $changed) { throw "The build is older than the last game change in $sha. Run Tools/build.sh." }

# --- Package: everything except debug output ----------------------------------
New-Item -ItemType Directory -Force $output | Out-Null
$work = Join-Path ([IO.Path]::GetTempPath()) "architects-release-$([Guid]::NewGuid().ToString('N'))"
$stage = Join-Path $work "stage\$name"
$test = Join-Path $work 'test'
New-Item -ItemType Directory -Force $stage, $test | Out-Null
try {
    robocopy $build $stage /E /XD *_DoNotShip *_BackUpThisFolder_ButDontShipItWithYourGame /XF *.pdb *.log /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying the build failed (robocopy $LASTEXITCODE)" }
    New-Item -ItemType Directory -Force "$stage\Licenses" | Out-Null
    Copy-Item 'Docs\ASSETS.md' "$stage\Licenses\ASSETS.md"
    Copy-Item 'Assets\Architects\ThirdParty\Rocketbox\LICENSE.md' "$stage\Licenses\Rocketbox-MIT.md"
    foreach ($font in 'barlow_condensed', 'ibm_plex_sans', 'ibm_plex_mono') { Copy-Item "Assets\Architects\Fonts\$font\OFL.txt" "$stage\Licenses\$font-OFL.txt" }
    if (Test-Path $zip) { Remove-Item $zip }
    $tar = Join-Path $env:SystemRoot 'System32\tar.exe'
    & $tar -a -c -f $zip -C (Split-Path $stage) $name; Assert-Exit 'Creating the ZIP'

    # --- Launch the game from the unpacked ZIP --------------------------------
    & $tar -x -f $zip -C $test; Assert-Exit 'Unpacking the ZIP'
    $log = Join-Path $work 'player.log'
    $game = Start-Process "$test\$name\TheArchitects.exe" -PassThru -ArgumentList '-screen-fullscreen 0 -screen-width 1280 -screen-height 720', "-logFile `"$log`""
    try {
        Start-Sleep -Seconds 25
        $game.Refresh()
        if ($game.HasExited) { throw "The packaged game exited with code $($game.ExitCode)." }
        if (-not $game.Responding -or $game.MainWindowHandle -eq 0) { throw 'The packaged game has no responding window.' }
        $errors = Select-String -Path $log -Pattern 'Exception', 'Crash!!!', 'Failed to load', 'error CS'
        if ($errors) { throw "The packaged game logged errors:`n$($errors.Line -join "`n")" }
    }
    finally { if (-not $game.HasExited) { $game.Kill(); $game.WaitForExit() } }
}
finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
Write-Host ("Packaged and launch-tested {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))
if ($PackageOnly) { return }

# --- Publish -------------------------------------------------------------------
$slug = gh repo view --json nameWithOwner --jq .nameWithOwner; Assert-Exit 'Reading the GitHub repository'
git fetch --quiet origin; Assert-Exit 'git fetch'
if (-not (git branch -r --contains $sha)) { throw "Commit $sha is not on GitHub yet. Push it first." }
$existing = (gh release list --limit 1000 --json tagName --jq '.[].tagName') -contains $Tag; Assert-Exit 'Listing releases'
if ($existing) {
    $tagged = gh api "repos/$slug/commits/$Tag" --jq .sha; Assert-Exit 'Reading the existing tag'
    if ($tagged -ne $sha) { throw "Release $Tag already points to $tagged, not $sha." }
    gh release upload $Tag $zip --clobber; Assert-Exit 'Uploading the ZIP'
    gh release edit $Tag --notes-file $notes; Assert-Exit 'Updating the notes'
}
else {
    gh release create $Tag $zip --target $sha --prerelease --title "The Architects $Tag (Windows x64)" --notes-file $notes; Assert-Exit 'Creating the release'
}

# --- Point README.md at this build ---------------------------------------------
$page = "https://github.com/$slug/releases/tag/$Tag"
$download = "https://github.com/$slug/releases/download/$Tag/$name.zip"
$readme = Join-Path $repo 'README.md'
$block = "<!-- latest-build -->`n**Latest playable build: [$name.zip]($download)** ([release notes]($page))`n<!-- /latest-build -->"
$text = [IO.File]::ReadAllText($readme)
$text = [regex]::Replace($text, '(?s)<!-- latest-build -->.*?<!-- /latest-build -->', $block)
[IO.File]::WriteAllText($readme, $text, (New-Object Text.UTF8Encoding($false)))
Write-Host "Release:  $page`nDownload: $download"
