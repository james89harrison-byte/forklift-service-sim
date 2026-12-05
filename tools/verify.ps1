# Windows twin of tools/verify.sh. Run from anywhere:
#   powershell -File tools/verify.ps1
# Downloads Godot 4.7.2 win64 into %LOCALAPPDATA%\forklift-godot\4.7.2
# when GODOT_BIN is unset and no 4.7.2 godot is on PATH.
# Screenshots run on the desktop (no xvfb). Forward+ first, then Compatibility.

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Set-Location $Root

$GodotVersion = "4.7.2"
$GodotZip = "Godot_v4.7.2-stable_win64.exe.zip"
$GodotSha = "731980f9608d61333e5baf54a2ef17210acc7a538446c0cb9969f002aca1e953"
$GodotUrl = "https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/$GodotZip"
$CacheDir = Join-Path $env:LOCALAPPDATA "forklift-godot\4.7.2"

function Fail([string]$Message) {
	Write-Host "FAIL: $Message"
	exit 1
}

function Test-GodotVersion([string]$Exe) {
	$reported = & $Exe --version 2>&1 | Out-String
	return $reported.Trim().StartsWith($GodotVersion)
}

function Resolve-Godot {
	if ($env:GODOT_BIN) {
		if (-not (Test-GodotVersion $env:GODOT_BIN)) {
			Fail "GODOT_BIN is not Godot $GodotVersion"
		}
		return $env:GODOT_BIN
	}
	$onPath = Get-Command godot -ErrorAction SilentlyContinue
	if ($onPath -and (Test-GodotVersion $onPath.Source)) {
		return $onPath.Source
	}
	$existing = Get-ChildItem -Path $CacheDir -Filter "*.exe" -Recurse -ErrorAction SilentlyContinue |
		Where-Object { $_.Name -like "*console*" } |
		Select-Object -First 1
	if (-not $existing) {
		$existing = Get-ChildItem -Path $CacheDir -Filter "*.exe" -Recurse -ErrorAction SilentlyContinue |
			Select-Object -First 1
	}
	if ($existing -and (Test-GodotVersion $existing.FullName)) {
		return $existing.FullName
	}
	New-Item -ItemType Directory -Force -Path $CacheDir | Out-Null
	$zipPath = Join-Path $CacheDir $GodotZip
	Write-Host "Downloading Godot $GodotVersion Windows editor ($GodotUrl)"
	Invoke-WebRequest -Uri $GodotUrl -OutFile $zipPath -UseBasicParsing
	$hash = (Get-FileHash -Algorithm SHA256 $zipPath).Hash.ToLower()
	if ($hash -ne $GodotSha) {
		Fail "Godot zip hash mismatch: $hash"
	}
	Expand-Archive -Path $zipPath -DestinationPath $CacheDir -Force
	$console = Get-ChildItem -Path $CacheDir -Filter "*console*.exe" -Recurse | Select-Object -First 1
	if ($console) {
		return $console.FullName
	}
	$any = Get-ChildItem -Path $CacheDir -Filter "*.exe" -Recurse | Select-Object -First 1
	if (-not $any) {
		Fail "Godot exe missing after unzip"
	}
	return $any.FullName
}

function Invoke-GodotLogged([string[]]$ArgumentList, [string]$Label, [string]$LogPath) {
	Write-Host "== $Label =="
	& $script:GodotExe @ArgumentList > $LogPath 2>&1
	$code = $LASTEXITCODE
	if ($code -ne 0) {
		Get-Content $LogPath
		Fail "$Label failed (exit $code)"
	}
	if (Select-String -Path $LogPath -Pattern "SCRIPT ERROR|Parse Error|Failed to load script" -Quiet) {
		Get-Content $LogPath
		Fail "$Label reported a script error"
	}
}

$GodotExe = Resolve-Godot
Write-Host "GODOT $(& $GodotExe --version)"
Write-Host "GODOT_BIN $GodotExe"

Invoke-GodotLogged @(
	"--headless", "--path", $Root, "--audio-driver", "Dummy", "--import"
) "import" (Join-Path $env:TEMP "forklift-import.txt")

$checkLog = Join-Path $env:TEMP "forklift-script-check.txt"
& $GodotExe --headless --path $Root --audio-driver Dummy --script res://tools/check_scripts.gd > $checkLog 2>&1
$checkCode = $LASTEXITCODE
Get-Content $checkLog
if ($checkCode -ne 0) {
	Fail "script check failed"
}
$checkText = Get-Content -Raw $checkLog
if ($checkText -notmatch "(?m)^SCRIPT_CHECK_OK\s*$") {
	Fail "script check did not print SCRIPT_CHECK_OK"
}

Write-Host "== tests =="
$testFiles = @(Get-ChildItem -Path (Join-Path $Root "tests") -Filter "*.gd" -File | Sort-Object Name)
if ($testFiles.Count -lt 1) {
	Fail "zero tests ran (no tests/*.gd)"
}
$ran = 0
foreach ($testFile in $testFiles) {
	$rel = "tests/" + $testFile.Name
	Write-Host "TEST $rel"
	$testLog = Join-Path $env:TEMP ("forklift-" + $testFile.BaseName + ".txt")
	& $GodotExe --headless --path $Root --audio-driver Dummy --script ("res://" + $rel) > $testLog 2>&1
	$testCode = $LASTEXITCODE
	Get-Content $testLog
	if ($testCode -ne 0) {
		Fail "$rel failed"
	}
	$ok = Select-String -Path $testLog -Pattern "^[A-Za-z0-9]+_OK$"
	if (-not $ok) {
		Fail "$rel did not print a *_OK line"
	}
	$ran += 1
}
if ($ran -lt 1) {
	Fail "zero tests ran"
}
Write-Host "TESTS_OK $ran"
Write-Host "GDUNIT4 skipped. Not added. SceneTree tests in tests/*.gd are the runner."

Invoke-GodotLogged @(
	"--headless", "--path", $Root, "--audio-driver", "Dummy", "--quit-after", "120"
) "smoke scenes/main.tscn" (Join-Path $env:TEMP "forklift-smoke.txt")
Write-Host "SMOKE_OK"

Write-Host "== screenshots =="
$shotDir = Join-Path $Root "artifacts\screenshots"
if (Test-Path $shotDir) {
	Remove-Item -Recurse -Force $shotDir
}
New-Item -ItemType Directory -Force -Path $shotDir | Out-Null

function Invoke-Shots([string]$Method, [string]$Driver) {
	Write-Host "SCREENSHOT_TRY method=$Method driver=$Driver"
	& $script:GodotExe `
		--path $Root `
		--rendering-driver $Driver `
		--rendering-method $Method `
		--audio-driver Dummy `
		--resolution 1920x1080 `
		--windowed `
		--disable-vsync `
		--script res://tools/screenshot.gd -- --out $shotDir
	return $LASTEXITCODE
}

function Test-Shots {
	foreach ($name in @("storage_unit", "for_sale_lot", "job_site", "truck_closeup", "crane")) {
		$path = Join-Path $shotDir ($name + ".png")
		if (-not (Test-Path $path)) {
			return $false
		}
		if ((Get-Item $path).Length -lt 8000) {
			return $false
		}
	}
	return $true
}

$shotMethod = "forward_plus"
$shotDriver = "vulkan"
$code = Invoke-Shots $shotMethod $shotDriver
if ($code -ne 0 -or -not (Test-Shots)) {
	Write-Host "Forward+ screenshots did not succeed. Falling back to Compatibility / OpenGL."
	if (Test-Path $shotDir) {
		Remove-Item -Recurse -Force $shotDir
	}
	New-Item -ItemType Directory -Force -Path $shotDir | Out-Null
	$shotMethod = "gl_compatibility"
	$shotDriver = "opengl3"
	$code = Invoke-Shots $shotMethod $shotDriver
	if ($code -ne 0 -or -not (Test-Shots)) {
		Fail "screenshots failed on Forward+ and on Compatibility"
	}
}
@(
	"method=$shotMethod"
	"driver=$shotDriver"
	"display=windows desktop"
) | Set-Content -Path (Join-Path $shotDir "renderer.txt") -Encoding ascii
Write-Host "VERIFY_OK tests=$ran renderer=$shotMethod screenshots=5"
exit 0
