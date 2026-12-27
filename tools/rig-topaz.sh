#!/bin/bash
# Backs up Topaz's installed folder before an in-game test run and puts it back afterwards.
#   rig-topaz.sh pre <dir>   md5 list -> <dir>/topaz.md5, copies -> <dir>/topaz-copy/
#   rig-topaz.sh post <dir>  restore changed files, remove the run's outputs, report the rest
# TOPAZ_DIR overrides the game's Topaz folder (for the script's own test); the running-game check
# is then skipped unless TOPAZ_GAME names a process to stand in for the game.
# Play data (keycounts.txt, TopazAttempts.txt, a KeyViewerLayout.json that existed before) is never restored
# from pre's copies: the player may have played since. The counts and the Stats mod's folder go back only
# from the copy a self-test made when it started (selftest-keep/), and only if no game ran after it.
set -euo pipefail

TD="${TOPAZ_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice/UMMMods/Topaz}"

usage() { echo "usage: rig-topaz.sh pre|post <dir>" >&2; exit 2; }
[ $# = 2 ] || usage
cmd=$1
dir=$(mkdir -p "$2" && cd "$2" && pwd)
[ -d "$TD" ] || { echo "rig-topaz: no Topaz folder at $TD" >&2; exit 2; }

sum_of() { if command -v md5 > /dev/null; then md5 -q "$1"; else md5sum "$1" | cut -d' ' -f1; fi; }

# Relative paths of the files worth backing up. TopazLog.txt is the mod's log: restoring it
# would only erase the run's evidence.
files()
{
    (cd "$TD" && find . -type f ! -name '*.dll' ! -name '*.cache' ! -name '*.log' \
        ! -name 'TopazLog*.txt' ! -path './Resources/*' ) | sed 's|^\./||' | sort
}

# put_back <copy> <live> <name> <find tests...>: makes the live files the tests pick equal to the copy.
# A file that differs goes back as copied; one the copy lacks was made by the run. What the run left is
# moved to <dir>/play-data-after-run/<name>, never deleted. Adds to $put.
put_back()
{
    local from=$1 to=$2 after="$dir/play-data-after-run/$3" f; shift 3
    [ -d "$to" ] || return 0
    while IFS= read -r f; do
        if [ -f "$from/$f" ] && [ -f "$to/$f" ] && [ "$(sum_of "$from/$f")" = "$(sum_of "$to/$f")" ]; then continue; fi
        if [ -f "$to/$f" ]; then mkdir -p "$after/$(dirname "$f")"; mv "$to/$f" "$after/$f"; fi
        if [ -f "$from/$f" ]; then mkdir -p "$to/$(dirname "$f")"; cp -p "$from/$f" "$to/$f"; fi
        put=$((put + 1))
    done < <({ (cd "$from" && find . -type f); (cd "$to" && find . "$@" -type f); } | sed 's|^\./||' | sort -u)
}

case "$cmd" in
pre)
    [ ! -e "$dir/topaz.md5" ] || { echo "rig-topaz: $dir/topaz.md5 exists; refusing to overwrite a backup" >&2; exit 2; }
    mkdir -p "$dir/topaz-copy"
    { files | grep -v '^selftest' || true; } | while IFS= read -r f; do
        printf '%s %s\n' "$(sum_of "$TD/$f")" "$f"
        mkdir -p "$dir/topaz-copy/$(dirname "$f")"
        cp -p "$TD/$f" "$dir/topaz-copy/$f"
    done > "$dir/topaz.md5"
    echo "topaz: backed up $(wc -l < "$dir/topaz.md5" | tr -d ' ') files to $dir"
    ;;
post)
    # Topaz rewrites Settings.xml when the game quits, which would undo the restore.
    if [ -z "${TOPAZ_DIR:-}" ] || [ -n "${TOPAZ_GAME:-}" ]; then
        ! pgrep -x "${TOPAZ_GAME:-ADanceOfFireAndIce}" > /dev/null \
            || { echo "rig-topaz: the game is running; quit it before post" >&2; exit 2; }
    fi
    [ -f "$dir/topaz.md5" ] || { echo "rig-topaz: no $dir/topaz.md5; run pre first" >&2; exit 2; }
    restored=0; removed=0; unexpected=0
    # The copy holds the first line of the TopazLog.txt it was made under, and Topaz starts that log
    # afresh in every game: the two differ once another game has run, and then its play data stays.
    keep="$TD/selftest-keep"
    if [ -f "$keep/session" ]; then
        if [ "$(head -1 "$TD/TopazLog.txt" 2> /dev/null)" = "$(cat "$keep/session")" ]; then
            put=0
            put_back "$keep/Topaz" "$TD" Topaz -maxdepth 1 '(' -name keycounts.txt -o -name TopazAttempts.txt ')'
            put_back "$keep/PrismStats" "$TD/../../PrismStats" PrismStats ! -path './frames/*'
            echo "topaz: play data put back, $put files (as the run left them: $dir/play-data-after-run)"
        else
            echo "topaz: play data left as is: a game ran after the self-test"
        fi
    fi
    rm -rf "${keep:?}" "${keep:?}.tmp"
    while IFS= read -r line; do
        sum=${line%% *}; f=${line#* }
        case "$f" in keycounts.txt|TopazAttempts.txt|KeyViewerLayout.json) continue ;; esac
        if [ ! -f "$TD/$f" ] || [ "$(sum_of "$TD/$f")" != "$sum" ]; then
            mkdir -p "$TD/$(dirname "$f")"
            cp -p "$dir/topaz-copy/$f" "$TD/$f"
            restored=$((restored + 1))
        fi
    done < "$dir/topaz.md5"
    while IFS= read -r f; do
        grep -qxF "$f" <(cut -d' ' -f2- "$dir/topaz.md5") && continue
        case "$f" in
        KeyViewerLayout.json|KeyViewer.json|*.pre-kv|*.corrupt-*|PrismWindows.txt|\
        Profiles/*.KeyViewerLayout.json|Profiles/*.KeyViewer.json|Profiles/selftest-*|\
        DmNote/selftest-*|selftest*)
            rm -f "$TD/$f"; removed=$((removed + 1)) ;;
        *)
            echo "unexpected $f"; unexpected=$((unexpected + 1)) ;;
        esac
    done < <(files)
    echo "topaz: restored $restored, removed $removed"
    [ "$unexpected" = 0 ] || exit 1
    ;;
*) usage ;;
esac
