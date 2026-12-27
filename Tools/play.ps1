<#
.SYNOPSIS
  Runs a finished Windows build without a person and reports what it measured. Exit 0 only when every check passed.
.EXAMPLE
  bash .claude/gdt/gdt.sh run --kind test -- powershell -NoProfile -ExecutionPolicy Bypass -File Tools/play.ps1 play -Build C:/FrogBox/Builds/SpaceTraveller/dev
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('play', 'ports', 'work', 'tour', 'views', 'bench', 'sound', 'combat', 'warship', 'stealth')][string]$Mode,
    [Parameter(Mandatory = $true)][string]$Build,
    [int]$Width = 1600, [int]$Height = 900, [int]$TimeoutMinutes = 45, [string]$Out = ''
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$exe = Join-Path $Build 'HumanityScattered.exe'
if (-not (Test-Path $exe)) { Write-Host "NOT RUN: $exe does not exist."; exit 3 }
if (-not $Out) { $Out = Join-Path $root "Logs/$Mode" }
# The player looks for relative paths beside its own data folder, not here.
if (-not [IO.Path]::IsPathRooted($Out)) { $Out = Join-Path $root $Out }
New-Item -ItemType Directory -Force $Out | Out-Null
Get-ChildItem $Out -File | Where-Object { $_.Extension -in '.png', '.json', '.log', '.wav', '.tsv' } | Remove-Item -Force
$flag = @{ play = '-hsPlay'; ports = '-hsPorts'; work = '-hsWork'; tour = '-hsTour'; views = '-hsViews'; bench = '-hsBench'; sound = '-hsSound'; combat = '-hsCombat'; warship = '-hsWarship'; stealth = '-hsStealth' }[$Mode]
$log = Join-Path $Out 'player.log'
$p = Start-Process -FilePath $exe -PassThru -ArgumentList @($flag, "`"$Out`"", '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height, '-logFile', "`"$log`"")
$null = $p.Handle
$sw = [Diagnostics.Stopwatch]::StartNew()
if (-not $p.WaitForExit($TimeoutMinutes * 60000)) { $p.Kill(); Write-Host "FAILED: timed out after $TimeoutMinutes min."; Get-Content $log -Tail 20; exit 1 }
$code = $p.ExitCode
Get-Content $log | Select-String -Pattern '^\[HS\]|Exception|^Shader error|NullReference' | Select-Object -First 90 | ForEach-Object { Write-Host $_.Line }
if (-not (Test-Path (Join-Path $Out "$Mode-results.json"))) { Write-Host 'FAILED: the player wrote no results.'; if ($code -eq 0) { $code = 1 } }
Write-Host ("Player '{0}' exit {1}, {2:N0} s, output {3}" -f $Mode, $code, $sw.Elapsed.TotalSeconds, $Out)
exit $code
