# Builds the Little Big Racing Adventure installer: out\LBRA-Setup.exe, one self-contained file (no .NET needed to run it).
#   1. LBA Assembler's engine (lba2cc.exe, statically linked), from the LBA Assembler repo beside this one -- the installer carries it in;
#   2. the game's pictures, if they aren't drawn yet (tools\make_art.ps1);
#   3. the voices, packed one pack a language into out\voices\voices-<EN..PO>.zip with their list, out\voices\voices.json (tools\pack_voices.py),
#      when -VoiceLines is given, else the ones there as they are -- the setup carries only the list, the packs are released beside it;
#   4. the setup's words checked (tools\setup_tx.py: a row in the six languages for every line it shows);
#   5. the installer, published as a single file, its version the build's date and time (yyyy.M.d.HHmm): an installed game's updater
#      takes a setup from the site only if it is no older than itself (Installer\Updater.cs).
# Windows PowerShell 5.1 or later; MSYS2's UCRT64 toolchain for the engine (C:\msys64), the .NET 10 SDK.
#   -Lba <folder>   another LBA Assembler checkout than the one beside this repo (a worktree, for a test build)
#   -Out <folder>   where the setup goes (out\)
#   -Version <v>    the setup's version (the build's date and time)
#   -VoiceLines <folder>  a `ScriptRoundTrip newlines --built <game> --out <folder>` export of a game built from the same LBA Assembler
#                   source as this setup: the clips are named by its text ids, which move when a line is put in before others
#                   (tools\voices_sync.py). Packed with Chatterbox's Python (D:\Chatterbox\venv: soundfile, numpy).
param([switch]$SkipEngine, [string]$Lba, [string]$Out, [string]$Version, [string]$VoiceLines)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$lba = if ($Lba) { (Resolve-Path $Lba).Path } else { Join-Path (Split-Path -Parent $root) 'LBAAssembler' }
if (-not (Test-Path (Join-Path $lba 'LBAAssembler.csproj'))) { throw "The LBA Assembler repo isn't beside this one ($lba)." }

if (-not $SkipEngine) {
    $env:PATH = 'C:\msys64\ucrt64\bin;C:\msys64\usr\bin;' + $env:PATH
    Push-Location (Join-Path $lba 'native\lba2-classic-community')
    try {
        cmake --build out/build/windows_ucrt64_static --target lba2cc
        if ($LASTEXITCODE -ne 0) { throw 'The engine did not build.' }
    } finally { Pop-Location }
}

if (-not (Test-Path (Join-Path $root 'Game\menu.png')) -or -not (Test-Path (Join-Path $root 'Installer\lbra.ico'))) {
    powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\make_art.ps1')
}

$voicesList = Join-Path $root 'out\voices\voices.json'
if ($VoiceLines) {
    & 'D:\Chatterbox\venv\Scripts\python.exe' (Join-Path $root 'tools\pack_voices.py') $VoiceLines
    if ($LASTEXITCODE -ne 0) { throw 'The voices did not pack.' }
} elseif (Test-Path $voicesList) {
    "Voices: out\voices\ as it is, packed {0} (-VoiceLines <export> packs them again)" -f (Get-Item $voicesList).LastWriteTime
} else { 'No voices (out\voices\voices.json): the new lines are shown, not spoken' }
# (the packs go beside the setup on the release, the setup downloads the languages the player chooses: release out\voices\voices-*.zip
# with out\LBRA-Setup.exe -- a setup run from out\ takes them from out\voices\ itself)

# (the setup's words: every line it shows has its row in the six languages, Installer\SETUPTX.TXT -- LBA Assembler's track words too)
$env:LBA_REPO = $lba
python (Join-Path $root 'tools\setup_tx.py') check
if ($LASTEXITCODE -ne 0) { throw "The setup's translation table has faults (tools\setup_tx.py check)." }

$out = if ($Out) { $Out } else { Join-Path $root 'out' }
if (-not $Version) { $Version = (Get-Date).ToString('yyyy.M.d.HHmm') }
# (the bug reports' key: a file beside the repos, never in them. Masked as BugReport.cs unmasks it. Without one the setup sends no reports)
$keyFile = Join-Path (Split-Path $root) 'lbra_report_key.txt'
$reportKey = ''
if (Test-Path $keyFile) {
    $mask = [Text.Encoding]::ASCII.GetBytes('LBRA-reports')
    $plain = [Text.Encoding]::ASCII.GetBytes((Get-Content $keyFile -Raw).Trim())
    $reportKey = -join (0..($plain.Length - 1) | ForEach-Object { ($plain[$_] -bxor $mask[$_ % $mask.Length]).ToString('X2') })
} else { Write-Host "No $keyFile`: this setup won't send bug reports" }
dotnet publish (Join-Path $root 'Installer\LBRAInstaller.csproj') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true "-p:Version=$Version" "-p:Lba=$lba" "-p:ReportKey=$reportKey" -o $out
if ($LASTEXITCODE -ne 0) { throw 'The installer did not build.' }
$exe = Join-Path $out 'LBRA-Setup.exe'
# (the engine as built, with its symbols: the setup's copy loses them when the icon goes in (GameIcon.cs, UpdateResource), and a crash
# or hang block's frames in a bug report, LBRA.exe+0x..., are named from this one: tools\resolve_crash.py <log> -- 2026-12-21, LBRA #36)
$symbols = Join-Path $out 'symbols'
New-Item -ItemType Directory -Force $symbols | Out-Null
Copy-Item (Join-Path $lba 'native\lba2-classic-community\out\build\windows_ucrt64_static\SOURCES\lba2cc.exe') (Join-Path $symbols "lba2cc-$Version.exe")
"{0} ({1:N0} MB), version {2}" -f $exe, ((Get-Item $exe).Length / 1MB), $Version
