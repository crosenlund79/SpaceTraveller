<#
.SYNOPSIS
  Runs a finished Windows build without a person and reports what it measured. Exit 0 only when every check passed.
.DESCRIPTION
  -Fast plays in simulated time: the same fixed step every frame, as fast as the computer manages, hardly anything drawn.
  Sound, frame times and pictures need real time and refuse it. See docs/TESTING.md.
  -Part runs only some parts of a playtest, for looking into one failure. -FailFast stops at the first failure.
.EXAMPLE
  bash .claude/gdt/gdt.sh run --kind test -- powershell -NoProfile -ExecutionPolicy Bypass -File Tools/play.ps1 play -Build C:/FrogBox/Builds/SpaceTraveller/dev
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('play', 'ports', 'work', 'tour', 'views', 'bench', 'sound', 'combat', 'warship', 'stealth', 'evil', 'worlds', 'saves')][string]$Mode,
    [Parameter(Mandatory = $true)][string]$Build,
    [int]$Width = 0, [int]$Height = 0, [int]$TimeoutMinutes = 0, [string]$Out = '',
    [switch]$Fast, [double]$Speed = 0, [string]$Part = '', [switch]$FailFast
)
$ErrorActionPreference = 'Stop'
if ($Fast -and $Mode -in 'sound', 'bench', 'tour', 'views') { Write-Host "NOT RUN: '$Mode' judges sound, frame times or pictures and needs real time."; exit 3 }
# A guard against runs that hang, no measure of speed: a hot laptop needs up to four times as long as a cool one. A run that hangs says where, instead of filling an evening.
if (-not $TimeoutMinutes) { $TimeoutMinutes = if ($Fast) { @{ play = 8; ports = 12; work = 15; combat = 15; warship = 12; stealth = 18; evil = 15; worlds = 18; saves = 8 }[$Mode] } else { @{ play = 10; ports = 22; work = 30; combat = 36; warship = 22; stealth = 50; evil = 30; worlds = 60; sound = 26 }[$Mode] }; if (-not $TimeoutMinutes) { $TimeoutMinutes = 30 } }
if (-not $Width) { $Width = if ($Fast) { 640 } else { 1600 } }; if (-not $Height) { $Height = if ($Fast) { 360 } else { 900 } }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$exe = Join-Path $Build 'HumanityScattered.exe'
if (-not (Test-Path $exe)) { Write-Host "NOT RUN: $exe does not exist."; exit 3 }
if (-not $Out) { $Out = Join-Path $root "Logs/$Mode" }
# The player looks for relative paths beside its own data folder, not here.
if (-not [IO.Path]::IsPathRooted($Out)) { $Out = Join-Path $root $Out }
New-Item -ItemType Directory -Force $Out | Out-Null
Get-ChildItem $Out -File | Where-Object { $_.Extension -in '.png', '.json', '.log', '.wav', '.tsv' } | Remove-Item -Force
$flag = @{ play = '-hsPlay'; ports = '-hsPorts'; work = '-hsWork'; tour = '-hsTour'; views = '-hsViews'; bench = '-hsBench'; sound = '-hsSound'; combat = '-hsCombat'; warship = '-hsWarship'; stealth = '-hsStealth'; evil = '-hsEvil'; worlds = '-hsWorlds'; saves = '-hsSaves' }[$Mode]
if ($Mode -eq 'saves' -and -not $env:HS_SAVES) { $env:HS_SAVES = Join-Path $root 'Tools/saves' }
$log = Join-Path $Out 'player.log'
$more = @('-hsLimit', ($TimeoutMinutes * 60 - 20)); if ($Fast) { $more += @('-hsFast', $Speed.ToString([Globalization.CultureInfo]::InvariantCulture)) }; if ($FailFast) { $more += '-hsFailFast' }; if ($Part) { $env:HS_PART = $Part }
$p = Start-Process -FilePath $exe -PassThru -ArgumentList (@($flag, "`"$Out`"", '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height, '-logFile', "`"$log`"") + $more)
$null = $p.Handle
$sw = [Diagnostics.Stopwatch]::StartNew()
if (-not $p.WaitForExit($TimeoutMinutes * 60000)) { $p.Kill(); Write-Host "FAILED: timed out after $TimeoutMinutes min."; Get-Content $log -Tail 20; exit 1 }
$code = $p.ExitCode
Get-Content $log | Select-String -Pattern '^\[HS\]|Exception|^Shader error|NullReference' | Select-Object -First 200 | ForEach-Object { Write-Host $_.Line }
if (-not (Test-Path (Join-Path $Out "$Mode-results.json"))) { Write-Host 'FAILED: the player wrote no results.'; if ($code -eq 0) { $code = 1 } }
Write-Host ("Player '{0}'{4} exit {1}, {2:N0} s, output {3}" -f $Mode, $code, $sw.Elapsed.TotalSeconds, $Out, $(if ($Fast) { ' (fast)' } else { '' }))
exit $code
