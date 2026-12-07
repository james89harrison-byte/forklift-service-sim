# Finds the installed Unreal Engine 5, points the project at it, and runs the bake-off build + screenshots.
#   .\run_bakeoff.ps1                  # shop bay (default)
#   .\run_bakeoff.ps1 -Scene truck_city
param(
  [ValidateSet("bay", "truck_city")]
  [string]$Scene = "bay"
)
$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "ForkliftBakeoff.uproject"
$py   = Join-Path $PSScriptRoot "Content\Python\bakeoff_build.py"
$shots = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path + "\shots"

$found = @()
$dat = "C:\ProgramData\Epic\UnrealEngineLauncher\LauncherInstalled.dat"
if (Test-Path $dat) {
  foreach ($e in (Get-Content $dat -Raw | ConvertFrom-Json).InstallationList) {
    if ($e.AppName -match '^UE_(5\.\d+)' -and (Test-Path (Join-Path $e.InstallLocation "Engine\Binaries\Win64\UnrealEditor.exe"))) {
      $found += [pscustomobject]@{ Ver = [version]$Matches[1]; Dir = $e.InstallLocation }
    }
  }
}
Get-ChildItem "C:\Program Files\Epic Games" -Directory -Filter "UE_5.*" -ErrorAction SilentlyContinue | ForEach-Object {
  if ($_.Name -match '^UE_(5\.\d+)' -and (Test-Path (Join-Path $_.FullName "Engine\Binaries\Win64\UnrealEditor.exe"))) {
    $found += [pscustomobject]@{ Ver = [version]$Matches[1]; Dir = $_.FullName }
  }
}
if (-not $found) {
  Write-Host "No Unreal Engine 5 install found." -ForegroundColor Red
  Write-Host "Open the Epic Games Launcher > Unreal Engine > Library > + and install the latest 5.x, then run this again."
  exit 1
}
$ue = $found | Sort-Object Ver -Descending | Select-Object -First 1
Write-Host "Using Unreal Engine $($ue.Ver) at $($ue.Dir)"
Write-Host "Scene: $Scene"

$json = Get-Content $proj -Raw | ConvertFrom-Json
$json.EngineAssociation = "$($ue.Ver)"
$json | ConvertTo-Json -Depth 6 | Set-Content $proj -Encoding UTF8

New-Item -ItemType Directory -Force $shots | Out-Null
Write-Host "Starting the editor. First launch compiles shaders and can take 10-30 minutes on this GPU. The editor closes itself when the 3 shots are written."
$env:BAKEOFF_RUN = "1"
$env:BAKEOFF_SCENE = $Scene
$exe = Join-Path $ue.Dir "Engine\Binaries\Win64\UnrealEditor.exe"
$p = Start-Process -FilePath $exe -ArgumentList @("`"$proj`"", "-dx12", "-NoSplash") -PassThru
$p.WaitForExit()
Write-Host "Editor exited with code $($p.ExitCode)."
Get-ChildItem $shots -Filter "unreal_*" -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "  $($_.FullName)  $($_.Length) bytes" }
$log = Join-Path $PSScriptRoot "bakeoff_build.log"
if (Test-Path $log) { Write-Host "--- bakeoff_build.log ---"; Get-Content $log }
