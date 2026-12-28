<#
.SYNOPSIS
  Runs the project's own Unity version in batch mode, WAITS for it, and returns an honest exit code.
.DESCRIPTION
  Unity.exe is a GUI program: calling it directly from a shell returns at once with exit code 0. This wrapper waits,
  prints compile errors and test totals, and exits 3 when Unity could not be run at all.
.EXAMPLE
  bash .claude/gdt/gdt.sh run --kind check -- powershell -NoProfile -ExecutionPolicy Bypass -File Tools/unity.ps1 check
  bash .claude/gdt/gdt.sh run --kind test  -- powershell -NoProfile -ExecutionPolicy Bypass -File Tools/unity.ps1 test
  bash .claude/gdt/gdt.sh run --kind build -- powershell -NoProfile -ExecutionPolicy Bypass -File Tools/unity.ps1 build -Output C:/FrogBox/Builds/SpaceTraveller/dev
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('check', 'setup', 'rebuild', 'test', 'build', 'preview')][string]$Mode,
    [string]$Output = '',
    [string]$Filter = '', # only the tests whose full name contains this, while working on something
    [int]$TimeoutMinutes = 60
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$version = ((Get-Content (Join-Path $root 'ProjectSettings/ProjectVersion.txt'))[0] -split ':')[1].Trim()
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if ($env:FROGBOX_UNITY_EDITOR) { $unity = $env:FROGBOX_UNITY_EDITOR }
if (-not (Test-Path $unity)) { Write-Host "NOT RUN: Unity $version is not installed."; exit 3 }
$lock = Join-Path $root 'Temp/UnityLockfile'
if (Test-Path $lock) {
    try { $s = [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None'); $s.Close() }
    catch { Write-Host 'NOT RUN: the project is open in another Unity Editor.'; exit 3 }
}
New-Item -ItemType Directory -Force (Join-Path $root 'Logs') | Out-Null
$log = Join-Path $root "Logs/unity-$Mode.log"
if (Test-Path $log) { Remove-Item $log -Force }
$a = @('-batchmode', '-projectPath', "`"$root`"", '-logFile', "`"$log`"")
switch ($Mode) {
    'check' { $a += @('-quit', '-nographics') }
    'setup' { $a += @('-executeMethod', 'HumanityScattered.EditorTools.ProjectSetup.RunBatch') }
    'rebuild' { $a += @('-executeMethod', 'HumanityScattered.EditorTools.ProjectSetup.RebuildBatch') }
    'preview' { $a += @('-executeMethod', 'HumanityScattered.EditorTools.ModelPreview.RunBatch') }
    'test'  { $results = Join-Path $root 'Logs/test-results.xml'
              if (Test-Path $results) { Remove-Item $results -Force }
              $a += @('-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$results`""); if ($Filter) { $a += @('-testFilter', $Filter) } }
    'build' { if (-not $Output) { Write-Host 'NOT RUN: -Output is required.'; exit 3 }
              $a += @('-executeMethod', 'HumanityScattered.EditorTools.PlayerBuilder.BuildBatch', '-hsOutput', "`"$Output`"") }
}
$sw = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $unity -ArgumentList $a -PassThru
$null = $p.Handle
if (-not $p.WaitForExit($TimeoutMinutes * 60000)) { $p.Kill(); Write-Host "FAILED: timed out after $TimeoutMinutes min."; exit 1 }
$code = $p.ExitCode
$text = if (Test-Path $log) { Get-Content $log } else { @() }
# Newly added files make Unity compile twice; C# errors that a later successful compile resolved are not errors.
$lastGood = ($text | Select-String -Pattern 'Tundra build success' | Select-Object -Last 1).LineNumber
if ($lastGood) { $text = @($text | Select-Object -First $lastGood | Where-Object { $_ -notmatch 'error CS\d+' }) + @($text | Select-Object -Skip $lastGood) }
$errors = @($text | Select-String -Pattern 'error CS\d+|invalid dependencies|cannot be found|Shader error in|: error:|Burst error|\[HS\]' | ForEach-Object { $_.Line } | Select-Object -Unique)
$errors | Select-Object -First 60 | ForEach-Object { Write-Host $_ }
$compile = @($errors | Where-Object { $_ -match 'error CS|Shader error' }).Count
if ($compile -gt 0 -and $code -eq 0) { $code = 1 }
if ($Mode -eq 'test') {
    if (Test-Path $results) {
        $run = ([xml](Get-Content $results -Raw)).'test-run'
        Write-Host "Tests: total $($run.total), passed $($run.passed), failed $($run.failed), skipped $($run.skipped)"
        ([xml](Get-Content $results -Raw)).SelectNodes('//test-case[@result="Failed"]') | ForEach-Object {
            Write-Host "FAILED $($_.fullname): $($_.failure.message.InnerText)" }
        if ([int]$run.failed -gt 0) { $code = 1 }
    } else { Write-Host 'FAILED: no test results were written.'; $code = 1 }
}
Write-Host ("Unity {0} '{1}' exit {2}, {3:N0} s, {4} compile/shader errors. Log: {5}" -f $version, $Mode, $code, $sw.Elapsed.TotalSeconds, $compile, $log)
exit $code
