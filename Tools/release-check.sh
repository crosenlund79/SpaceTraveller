#!/bin/bash
# Tests, builds, packages and plays one milestone. Everything is played on the unpacked zip, so on exactly what is published.
#   1. rule tests   2. release build and zip   3. every playtest completely, in simulated time, several at once
#   4. representative playtests at normal speed, one after the other: flight, collision, combat, a whole mission, sound, frame times
# Usage: bash Tools/release-check.sh M007            (SKIP=test,build,fast,real leaves steps out; FAST="..." and REAL="..." choose others)
# Stops when tests or build fail. A failed playtest does not stop the others, but the script then ends with 1. See docs/TESTING.md.
cd "$(dirname "$0")/.." || exit 3
name=${1:?name of the milestone, for example M007}; g() { bash .claude/gdt/gdt.sh run --kind "$1" -- "${@:2}"; }; ps="powershell -NoProfile -ExecutionPolicy Bypass -File"; bad=0; export BUILD=C:/FrogBox/Builds/SpaceTraveller/$name-release-check/HumanityScattered
REAL=${REAL:-play combat:bounty,duel warship:propulsion,weapons stealth:retrieval sound bench}
if [[ $SKIP != *test* ]]; then g test $ps Tools/unity.ps1 test || { echo "STEP tests: FAILED"; exit 1; }; echo "STEP tests: passed"; fi
if [[ $SKIP != *build* ]]; then g build $ps Tools/unity.ps1 build -Output "C:/FrogBox/Builds/SpaceTraveller/$name" || { echo "STEP build: FAILED"; exit 1; }; echo "STEP build: ok"; python Tools/package.py "$name" || exit 1; fi
if [[ $SKIP != *fast* ]]; then if bash Tools/test.sh fast $FAST; then echo "STEP simulated playtests: passed"; else echo "STEP simulated playtests: FAILED"; bad=1; fi; fi
if [[ $SKIP != *real* ]]; then if bash Tools/test.sh real $REAL; then echo "STEP normal speed playtests: passed"; else echo "STEP normal speed playtests: FAILED"; bad=1; fi; fi
exit $bad
