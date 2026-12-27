<!-- >>> FrogBox GDT (managed by the GameDevTracker installer; edits inside are replaced) -->
## FrogBox status reporting (GameDevTracker)

Hooks report session activity automatically. Reporting is best-effort: if it fails or is silent, carry on and don't debug it unless asked.
- Run real builds, compile checks and tests through the reporter so their results are recorded honestly (exit 3 = not run; pass `--dry-run` for a dry run):
  `bash .claude/gdt/gdt.sh run --kind build|check|test -- <command>` (PowerShell tool: `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/gdt/gdt.ps1 run --kind ... -- <command>`)
- When the whole commission is finished and verified, not merely at the end of a reply: `bash .claude/gdt/gdt.sh commission completed` (same `gdt.ps1` form in PowerShell).
- Claude Code on the web (`CLAUDE_CODE_REMOTE=true`): publishing needs the tracker repository (`tracker_repo` in `.claude/gdt/config.json`) attached to the session. At the start of your first turn, if it isn't attached yet, attach it once with `add_repo` (push access; no clone or other work in it is needed), then run `bash .claude/gdt/gdt.sh flush` to publish what the hooks queued. Later hooks publish on their own. If attaching is unavailable, refused or fails, don't try again in this session and carry on: reporting never blocks the work.
- Never claim a build, check or test result you didn't run. Don't edit `.claude/gdt/`.
<!-- <<< FrogBox GDT -->

## Testing

Read `docs/TESTING.md` before testing. In short (Git Bash; these report to the tracker by themselves):
- Rules first: `bash Tools/test.sh unit [Filter]`. A fault in a rule gets a rule test that fails before it is fixed.
- One failure: `FAILFAST=1 bash Tools/test.sh fast <mode>:<part>`, then read the `DIAG` lines and `fail-<n>.png`. Do not replay whole modes for it.
- Everything, in simulated time: `bash Tools/test.sh fast`. Normal speed only for sound, frame times, pictures and the final release files.
- Release: `bash Tools/release-check.sh M<nnn>`. No release zip for anything less.
- Game code that must run while paused uses `GameClock.Now` and `GameClock.Delta`, never `Time.unscaledTime`.
- Never raise `Time.timeScale` to save time, and never loosen a check to make a run pass.
