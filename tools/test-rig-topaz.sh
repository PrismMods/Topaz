#!/bin/bash
# Runs rig-topaz.sh pre/post on scratch folders (never the game's) and checks what it keeps,
# restores, removes and reports.
set -euo pipefail

RIG="$(cd "$(dirname "$0")" && pwd)/rig-topaz.sh"
WORK=$(mktemp -d "${TMPDIR:-/tmp}/rig-topaz-test.XXXXXX")
trap 'rm -rf "$WORK"' EXIT
fails=0

check() # <description> <command...>
{
    local what=$1; shift
    if "$@"; then :; else echo "FAIL $what"; fails=$((fails + 1)); fi
}

# Scenario 1: no layout before the run.
TD="$WORK/one/Topaz"; R="$WORK/one/run"
mkdir -p "$TD/Resources" "$TD/Profiles"
echo settings > "$TD/Settings.xml"
echo 'A 10' > "$TD/keycounts.txt"
echo dll > "$TD/Topaz.dll"
echo res > "$TD/Resources/a.bin"

TOPAZ_DIR="$TD" bash "$RIG" pre "$R" > /dev/null
check "pre writes the md5 list" test -s "$R/topaz.md5"
check "pre skips dlls" bash -c "! grep -q 'Topaz.dll' '$R/topaz.md5'"
check "pre skips Resources" bash -c "! grep -q 'Resources/' '$R/topaz.md5'"

echo migrated > "$TD/Settings.xml"
echo 'A 12' > "$TD/keycounts.txt"
echo '{}' > "$TD/KeyViewerLayout.json"
echo old > "$TD/Settings.xml.pre-kv"
echo test > "$TD/Profiles/selftest-a.xml"
echo note > "$TD/notes.txt"

set +e
out=$(TOPAZ_DIR="$TD" bash "$RIG" post "$R")
code=$?
set -e
check "post exits 1 on an unexpected file" test "$code" = 1
check "Settings.xml restored" test "$(cat "$TD/Settings.xml")" = settings
check "keycounts.txt kept" test "$(cat "$TD/keycounts.txt")" = 'A 12'
check "new layout removed" test ! -e "$TD/KeyViewerLayout.json"
check ".pre-kv removed" test ! -e "$TD/Settings.xml.pre-kv"
check "test profile removed" test ! -e "$TD/Profiles/selftest-a.xml"
check "notes.txt kept" test -e "$TD/notes.txt"
check "notes.txt reported" bash -c "grep -qx 'unexpected notes.txt' <<< \"\$1\"" _ "$out"
check "summary line" bash -c "grep -qx 'topaz: restored 1, removed 3' <<< \"\$1\"" _ "$out"

# Scenario 2: a layout that existed before the run is play data, kept even when changed.
TD="$WORK/two/Topaz"; R="$WORK/two/run"
mkdir -p "$TD"
echo settings > "$TD/Settings.xml"
echo '{"a":1}' > "$TD/KeyViewerLayout.json"
TOPAZ_DIR="$TD" bash "$RIG" pre "$R" > /dev/null
echo '{"a":2}' > "$TD/KeyViewerLayout.json"
set +e
out=$(TOPAZ_DIR="$TD" bash "$RIG" post "$R")
code=$?
set -e
check "clean post exits 0" test "$code" = 0
check "old layout kept" test "$(cat "$TD/KeyViewerLayout.json")" = '{"a":2}'
check "clean summary" bash -c "grep -qx 'topaz: restored 0, removed 0' <<< \"\$1\"" _ "$out"

# Scenario 3: post refuses while the game runs (TOPAZ_GAME stands in for its process name),
# and keeps play data out of the restore.
TD="$WORK/three/Topaz"; R="$WORK/three/run"
mkdir -p "$TD"
echo settings > "$TD/Settings.xml"
echo 'lvl 3' > "$TD/TopazAttempts.txt"
TOPAZ_DIR="$TD" bash "$RIG" pre "$R" > /dev/null
echo migrated > "$TD/Settings.xml"
echo 'lvl 4' > "$TD/TopazAttempts.txt"
sleep 30 & game=$!
set +e
TOPAZ_DIR="$TD" TOPAZ_GAME=sleep bash "$RIG" post "$R" > /dev/null 2>&1
code=$?
set -e
kill "$game"; wait "$game" 2> /dev/null || true
check "post exits 2 while the game runs" test "$code" = 2
check "nothing restored while the game runs" test "$(cat "$TD/Settings.xml")" = migrated
TOPAZ_DIR="$TD" bash "$RIG" post "$R" > /dev/null
check "Settings.xml restored after the game quits" test "$(cat "$TD/Settings.xml")" = settings
check "TopazAttempts.txt kept" test "$(cat "$TD/TopazAttempts.txt")" = 'lvl 4'

if [ "$fails" = 0 ]; then echo "rig-topaz test: PASS"; else echo "rig-topaz test: FAIL ($fails)"; exit 1; fi
