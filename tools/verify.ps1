# Windows twin of tools/verify.sh. Downloads Godot 4.7.2 win64 when it is not cached.
# Screenshots open a window and use the project renderer (Forward+ on the RX 580).
# There is no Xvfb on Windows. Linux CI uses xvfb + the Compatibility renderer.
$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$Version = "4.7.2"
$ZipName = "Godot_v$Version-stable_win64.exe.zip"
$ZipUrl = "https://github.com/godotengine/godot-builds/releases/download/$Version-stable/$ZipName"
$ZipSha = "731980f9608d61333e5baf54a2ef17210acc7a538446c0cb9969f002aca1e953"
$Cache = Join-Path $env:LOCALAPPDATA "godot\$Version"
$Shots = @("storage_unit", "for_sale_lot", "job_site", "truck_closeup", "crane")

function Fail([string]$Message) {
    Write-Host "FAIL: $Message"
    exit 1
}

function Test-GodotVersion([string]$Bin) {
    $ver = & $Bin --version 2>&1 | Out-String
    return $ver.Trim().StartsWith($Version)
}

function Resolve-Godot {
    if ($env:GODOT -and (Test-Path $env:GODOT) -and (Test-GodotVersion $env:GODOT)) {
        return $env:GODOT
    }
    $cached = Get-ChildItem -Path $Cache -Filter "Godot_v$Version-stable_win64*.exe" -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending
    foreach ($item in $cached) {
        if ($item.Name -like "*console*") {
            if (Test-GodotVersion $item.FullName) { return $item.FullName }
        }
    }
    foreach ($item in $cached) {
        if (Test-GodotVersion $item.FullName) { return $item.FullName }
    }
    $cmd = Get-Command godot -ErrorAction SilentlyContinue
    if ($cmd -and (Test-GodotVersion $cmd.Source)) {
        return $cmd.Source
    }

    New-Item -ItemType Directory -Force -Path $Cache | Out-Null
    $zip = Join-Path $Cache $ZipName
    Write-Host "Downloading Godot $Version"
    Invoke-WebRequest -Uri $ZipUrl -OutFile $zip
    $hash = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash.ToLower()
    if ($hash -ne $ZipSha) {
        Fail "Godot zip hash mismatch"
    }
    Expand-Archive -Path $zip -DestinationPath $Cache -Force
    $exe = Get-ChildItem -Path $Cache -Filter "*console*.exe" | Select-Object -First 1
    if (-not $exe) {
        $exe = Get-ChildItem -Path $Cache -Filter "Godot_v$Version-stable_win64.exe" | Select-Object -First 1
    }
    if (-not $exe) { Fail "Godot exe was not in the zip" }
    return $exe.FullName
}

function Invoke-Godot {
    param([string[]]$GodotArgs, [switch]$PassThru)
    Write-Host ("+ godot " + ($GodotArgs -join " "))
    $output = & $script:GodotBin @GodotArgs 2>&1 | Out-String
    $code = $LASTEXITCODE
    if ($PassThru) {
        Write-Host $output
    }
    if ($code -ne 0) {
        if (-not $PassThru) { Write-Host $output }
        Fail "godot exited $code"
    }
    if ($output -match "Parse Error|SCRIPT ERROR|Failed to load script") {
        if (-not $PassThru) { Write-Host $output }
        Fail "godot reported a script error"
    }
    return $output
}

$GodotBin = Resolve-Godot
$verLine = & $GodotBin --version
Write-Host "Godot $verLine ($GodotBin)"

Write-Host "== Import =="
Invoke-Godot @("--headless", "--path", $Root, "--import") | Out-Null

Write-Host "== Script check =="
$scripts = Get-ChildItem -Path $Root -Recurse -Filter *.gd | Where-Object {
    $full = $_.FullName
    $full -notmatch '[\\/]\.godot[\\/]' -and $full -notmatch '[\\/]addons[\\/]' -and $full -notmatch '[\\/]artifacts[\\/]'
}
if (-not $scripts) { Fail "no .gd files to check" }
foreach ($scriptFile in $scripts) {
    $rel = $scriptFile.FullName.Substring($Root.Length).TrimStart('\', '/') -replace '\\', '/'
    Invoke-Godot @("--headless", "--path", $Root, "--check-only", "--script", "res://$rel") | Out-Null
    Write-Host "ok $rel"
}
Write-Host "Script check passed ($($scripts.Count) files)"

Write-Host "== Tests =="
$tests = @(Get-ChildItem -Path (Join-Path $Root "tests") -Filter *.gd -ErrorAction SilentlyContinue)
if ($tests.Count -eq 0) { Fail "no tests ran (tests/*.gd is empty)" }
foreach ($test in $tests) {
    $rel = "tests/" + $test.Name
    Write-Host "-- $rel"
    $log = Invoke-Godot @("--headless", "--path", $Root, "--script", "res://$rel") -PassThru
    if ($log -notmatch '(^|\s)[A-Za-z0-9_]+_OK(\s|$)') {
        Fail "$($test.Name) did not print a *_OK line"
    }
}
$gdunit = Join-Path $Root "addons\gdUnit4\bin\GdUnitCmdTool.gd"
if (Test-Path $gdunit) {
    Write-Host "== gdUnit4 =="
    Invoke-Godot @(
        "--headless", "--path", $Root,
        "--script", "res://addons/gdUnit4/bin/GdUnitCmdTool.gd",
        "--", "-a", "res://tests", "-c", "--ignoreHeadlessMode"
    ) -PassThru | Out-Null
} else {
    Write-Host "gdUnit4 not installed; tests/*.gd only (see tests/README.md)"
}
Write-Host "Tests passed ($($tests.Count) scripts)"

Write-Host "== Smoke: scenes/main.tscn =="
Invoke-Godot @("--headless", "--path", $Root, "--quit-after", "120") | Out-Null
Write-Host "Smoke passed"

Write-Host "== Perf scene load (headless, not a budget gate) =="
$env:PERF_SECONDS = "2"
$perf = Invoke-Godot @(
    "--headless", "--path", $Root, "res://scenes/perf/perf_test.tscn",
    "--", "--seconds", "2"
) -PassThru
if ($perf -notmatch '(^|\s)PERF_OK(\s|$)') { Fail "perf scene did not print PERF_OK" }
Remove-Item Env:PERF_SECONDS -ErrorAction SilentlyContinue

Write-Host "== Screenshots =="
$shotDir = Join-Path $Root "artifacts\screenshots"
if (Test-Path $shotDir) { Remove-Item -Recurse -Force $shotDir }
New-Item -ItemType Directory -Force -Path $shotDir | Out-Null
$shotArgs = @("--path", $Root, "--audio-driver", "Dummy", "--resolution", "1280x720", "--script", "res://tools/screenshot.gd")
if ($env:VERIFY_SCREENSHOT_DRIVER -eq "opengl3") {
    $shotArgs = @(
        "--path", $Root,
        "--audio-driver", "Dummy",
        "--rendering-driver", "opengl3",
        "--rendering-method", "gl_compatibility",
        "--resolution", "1280x720",
        "--script", "res://tools/screenshot.gd"
    )
}
$shotLog = Invoke-Godot $shotArgs -PassThru
if ($shotLog -notmatch 'SCREENSHOT_OK') { Fail "screenshots did not print SCREENSHOT_OK" }
foreach ($name in $Shots) {
    $png = Join-Path $shotDir "$name.png"
    if (-not (Test-Path $png)) { Fail "missing $png" }
    if ((Get-Item $png).Length -lt 8000) { Fail "$png is too small" }
}
Add-Content -Path (Join-Path $shotDir "renderer.txt") -Value "command=windows project renderer (Forward+ unless VERIFY_SCREENSHOT_DRIVER=opengl3)"
Write-Host "Screenshots passed"
Write-Host "VERIFY_OK"
