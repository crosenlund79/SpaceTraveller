#!/bin/bash
# One entry for everyday testing. Rebuilds only when the game changed, plays in simulated time, several playtests side by side.
#   bash Tools/test.sh unit [Filter]                 rules only, no build
#   bash Tools/test.sh fast [mode[:part,part]] ...   default: every part of play work ports combat warship stealth evil worlds saves
#   bash Tools/test.sh real mode[:part,part] ...     the same at normal speed, one after the other
# JOBS=3 playtests at once (fast only), FAILFAST=1 stops each at its first failure, BUILD=<folder> plays a finished build instead.
# Exit 0 only when everything that was asked for ran and passed. Results: Logs/fast-<mode>[-<first part>]/, or Logs/real-.... See docs/TESTING.md.
cd "$(dirname "$0")/.." || exit 3
ps="powershell -NoProfile -ExecutionPolicy Bypass -File"; g() { bash .claude/gdt/gdt.sh run --kind "$1" -- "${@:2}"; }; kind=$1; shift
case $kind in
  unit) g test $ps Tools/unity.ps1 test ${1:+-Filter "$1"}; exit $?;;
  fast|real) ;;
  *) sed -n 2,7p "$0"; exit 3;;
esac
# Together these are every part of every playtest. Long ones are split into parts that do not need each other.
all="worlds:sol,alphacen,lalande,gliese887 worlds:map,trade worlds:gliese1061,yzceti,teegarden worlds:wolf1061,gliese687,gliese876 evil:station,menus,companion,mining,cruise evil:signal,derelict,facility,anomaly evil:gliese stealth:retrieval,derelict stealth:caught,sabotage combat:traffic,bounty,duel,run,npc work warship stealth:broker,signature,approach combat:protection,distress,escort,defeat ports play saves"
[ $# = 0 ] && { [ $kind = fast ] && set -- $all || { echo "NOT RUN: name a playtest"; exit 3; }; }
mkdir -p Logs; dev=${BUILD:-C:/FrogBox/Builds/SpaceTraveller/dev}
if [ -z "$BUILD" ]; then
  # Everything the player is made of; tests, documents and the Burst files Unity rewrites by itself are not.
  stamp=$({ git ls-files -co --exclude-standard Assets Packages ProjectSettings | grep -v "/Tests/\|BurstAotSettings" | sort | tr '\n' '\0' | xargs -0 sha1sum 2>/dev/null; find Assets/HumanityScattered/Audio -type f -printf '%p %s\n' | sort; } | sha1sum | cut -c1-40)
  if [ "$stamp" = "$(cat Logs/dev-build.stamp 2>/dev/null)" ] && [ -f "$dev/HumanityScattered.exe" ]; then echo "Build is up to date"; else
    if powershell -NoProfile -Command "exit [int][bool](Get-Process HumanityScattered -ErrorAction SilentlyContinue | Where-Object { \$_.Path -like '*\\dev\\*' })"; then :; else echo "NOT RUN: the game still runs from $dev, a build cannot replace it."; exit 3; fi
    rm -f Logs/dev-build.stamp; g build $ps Tools/unity.ps1 build -Output "$dev" > Logs/dev-build.txt 2>&1 || { grep -i "error\|fail\|not run" Logs/dev-build.txt | head -20; tail -1 Logs/dev-build.txt; exit 1; }; echo "$stamp" > Logs/dev-build.stamp; tail -1 Logs/dev-build.txt; fi
fi
one() {
  m=${1%%:*}; p=; [[ $1 == *:* ]] && p=${1#*:}; o=Logs/$kind-$m${p:+-${p%%,*}}; mkdir -p $o
  g test $ps Tools/play.ps1 $m -Build "$dev" -Out $o $([ $kind = fast ] && echo -Fast) ${p:+-Part "$p"} ${FAILFAST:+-FailFast} > $o.txt 2>&1; code=$?
  { echo "== $1: $(grep -c '^\[HS\] PASS' $o/player.log) passed, $(grep -c '^\[HS\] FAIL' $o/player.log) failed, exit $code"; grep '^\[HS\] FAIL\|^\[HS\] DIAG\|NOT RUN\|^FAILED' $o.txt | cut -c1-900; grep '^\[HS\] Played' $o/player.log; } 2>/dev/null; return $code
}
bad=0; if [ $kind = real ]; then for x in "$@"; do one $x || bad=1; done; exit $bad; fi
export -f one g; export ps kind dev FAILFAST; printf '%s\n' "$@" | xargs -P ${JOBS:-3} -I{} bash -c 'one {}' || bad=1; exit $bad
