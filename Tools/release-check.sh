#!/bin/bash
# Tests, builds, packages and plays one milestone, one heavy job at a time. Stops at the first step that cannot run; a failed playtest does not stop the next one.
# Usage: bash Tools/release-check.sh M005 "play work ports sound combat"   (SKIP=test,build leaves steps out)
cd "$(dirname "$0")/.." || exit 3
name=$1; modes=$2; g() { bash .claude/gdt/gdt.sh run --kind "$1" -- "${@:2}"; }; ps="powershell -NoProfile -ExecutionPolicy Bypass -File"; bad=0
if [[ $SKIP != *test* ]]; then g test $ps Tools/unity.ps1 test || { echo "STEP tests: FAILED"; exit 1; }; echo "STEP tests: passed"; fi
if [[ $SKIP != *build* ]]; then g build $ps Tools/unity.ps1 build -Output "C:/FrogBox/Builds/SpaceTraveller/$name" || { echo "STEP build: FAILED"; exit 1; }; echo "STEP build: ok"; python Tools/package.py "$name" || exit 1; fi
for m in $modes; do
  if g test $ps Tools/play.ps1 "$m" -Build "C:/FrogBox/Builds/SpaceTraveller/$name-release-check/HumanityScattered" -Out "Logs/release-$name-$m"; then echo "STEP $m: passed"; else echo "STEP $m: FAILED"; bad=1; fi
done
exit $bad
