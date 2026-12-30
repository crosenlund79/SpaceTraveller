#!/bin/bash
# Tests, builds, packages and plays one milestone. Everything is played on the unpacked zip, so on exactly what is published.
#   1. rule tests   2. release build and zip   3. frame times and sound, first, because a laptop that has worked for half an hour is slower
#   4. every playtest completely, in simulated time, several at once
#   5. representative playtests at normal speed, one after the other: flight, collision, combat, a whole mission
# Usage: bash Tools/release-check.sh M007            (SKIP=test,build,measure,fast,real leaves steps out; FAST="..." and REAL="..." choose others)
# Stops when tests or build fail. A failed playtest does not stop the others, but the script then ends with 1. See docs/TESTING.md.
cd "$(dirname "$0")/.." || exit 3
name=${1:?name of the milestone, for example M007}; g() { bash .claude/gdt/gdt.sh run --kind "$1" -- "${@:2}"; }; ps="powershell -NoProfile -ExecutionPolicy Bypass -File"; bad=0; export BUILD=C:/FrogBox/Builds/SpaceTraveller/$name-release-check/HumanityScattered
REAL=${REAL:-play worlds:map,trade evil:station,menus,companion,cruise evil:derelict,facility combat:bounty,duel warship:propulsion,weapons stealth:retrieval}
# The recordings are not in Git. Without them the game builds with synthesised stand-ins, which nobody should publish by accident.
python -B Tools/audio.py verify || { echo "NOT RUN: recordings are missing from Assets/HumanityScattered/Audio/Generated. Copy C:/FrogBox/Assets/SpaceTraveller/audio from the computer that has it, then: python Tools/audio.py make"; exit 3; }
if [[ $SKIP != *test* ]]; then g test $ps Tools/unity.ps1 test || { echo "STEP tests: FAILED"; exit 1; }; echo "STEP tests: passed"; fi
if [[ $SKIP != *build* ]]; then g build $ps Tools/unity.ps1 build -Output "C:/FrogBox/Builds/SpaceTraveller/$name" || { echo "STEP build: FAILED"; exit 1; }; echo "STEP build: ok"; python Tools/package.py "$name" || exit 1; fi
if [[ $SKIP != *measure* ]]; then echo "Cooling down for ${COOL:=300} s"; sleep $COOL; if bash Tools/test.sh real bench; r=$?; echo "Cooling down for $COOL s"; sleep $COOL; bash Tools/test.sh real sound && [ $r = 0 ]; then echo "STEP frame times and sound: passed"; else echo "STEP frame times and sound: FAILED"; bad=1; fi; fi
if [[ $SKIP != *fast* ]]; then if bash Tools/test.sh fast $FAST; then echo "STEP simulated playtests: passed"; else echo "STEP simulated playtests: FAILED"; bad=1; fi; fi
if [[ $SKIP != *real* ]]; then if bash Tools/test.sh real $REAL; then echo "STEP normal speed playtests: passed"; else echo "STEP normal speed playtests: FAILED"; bad=1; fi; fi
exit $bad
