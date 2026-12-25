#!/bin/bash
# Build and install into the game: deploy.sh [UMM|ML]
# Default: ML on a MelonLoader install that has no UMM Topaz, else UMM.
set -e
source "$(dirname "$0")/tools/payload.sh"

GAME_DIR="${ADOFAI_ROOT:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice}"
LOADER="$1"
if [ -z "$LOADER" ]; then
    LOADER=UMM
    [ -f "$GAME_DIR/MelonLoader/net35/MelonLoader.dll" ] && [ ! -f "$GAME_DIR/UMMMods/Topaz/Info.json" ] && LOADER=ML
fi
case "$LOADER" in UMM|ML) ;; *) echo "Usage: deploy.sh [UMM|ML]" >&2; exit 1 ;; esac

# Two loader layouts: MelonLoader + UMMCompat reads UMMMods/, native UMM and Celestine read Mods/.
# Prefer the one that holds mods (a folder with an Info.json; a stray temp/ is not one), as
# Sapphire's deploy.sh does: a stale UMMMods/ once took installs the game never loaded.
UMM_N=0; [ -d "$GAME_DIR/UMMMods" ] && UMM_N=$(find "$GAME_DIR/UMMMods" -mindepth 2 -maxdepth 2 -name Info.json | wc -l)
MODS_N=0; [ -d "$GAME_DIR/Mods" ]    && MODS_N=$(find "$GAME_DIR/Mods"    -mindepth 2 -maxdepth 2 -name Info.json | wc -l)
if [ "$UMM_N" -gt 0 ]; then MODS_DIR="$GAME_DIR/UMMMods"
elif [ "$MODS_N" -gt 0 ] || [ -d "$GAME_DIR/Mods" ]; then MODS_DIR="$GAME_DIR/Mods"
elif [ -d "$GAME_DIR/UMMMods" ]; then MODS_DIR="$GAME_DIR/UMMMods"
else echo "ERROR: no UMMMods/ or Mods/ under $GAME_DIR (set ADOFAI_ROOT?)" >&2; exit 1
fi

# Compile-time reference only — the copy the game runs is installed by PrismBootstrap. Fetched
# rather than committed so the checked-in tree never disagrees with the published release.
[ -f "$(dirname "$0")/lib/PrismLib.dll" ] || "$(dirname "$0")/lib/update-prismlib.sh"
[ -f "$(dirname "$0")/lib/PrismLib.UI.dll" ] && [ -f "$(dirname "$0")/lib/Facet.0.2.dll" ] || "$(dirname "$0")/lib/update-prismlib.sh"
[ -f "$(dirname "$0")/lib/Facet.0.2.dll" ] || { echo "lib/Facet.0.2.dll is missing. On a dev machine PrismLib's ./dev.sh puts it here (its tools/update-facet.sh refreshes only PrismLib's lib/); otherwise it comes with the next PrismLib release, through lib/update-prismlib.sh." >&2; exit 1; }

# The PrismLib bootstrap sources Topaz/Util vendors must match PrismLib's (PRISMLIB_ROOT, default
# ../PrismLib beside this repo; skipped when that checkout is absent).
PRISMLIB_ROOT="${PRISMLIB_ROOT:-$(dirname "$0")/../PrismLib}"
if [ -x "$PRISMLIB_ROOT/tools/check-vendored.sh" ]; then
    "$PRISMLIB_ROOT/tools/check-vendored.sh" "$(dirname "$0")"/Topaz/Util/{PrismBootstrap,PrismSettingRows,PrismShortcut,PrismModHost}.cs \
        || { echo "FAIL: copy $PRISMLIB_ROOT/bootstrap/ over the STALE Topaz/Util files" >&2; exit 1; }
fi

CONFIG=Debug
dotnet build Topaz/Topaz.csproj -c "$CONFIG" -p:LoaderTarget=$LOADER > /dev/null

if [ "$LOADER" = ML ]; then
    stage_ml "$GAME_DIR" "$CONFIG"
    cmp -s "Topaz/bin/ml/$CONFIG/Topaz.dll" "$GAME_DIR/Mods/Topaz.dll" || { echo "ERROR: deployed dll does not match build output" >&2; exit 1; }
    echo "Deployed the ML build to $GAME_DIR/Mods/Topaz.dll"
    exit
fi

stage_umm "$MODS_DIR" "$CONFIG"
MODS_DIR="$MODS_DIR/Topaz"
# UMM's ParseVersion strips non-digits from each dotted piece and Int32.Parses it, so
# "1.3.5-b1" is fine (-> 1.3.51) but a piece with NO digit ("dev") throws and the mod is
# silently skipped at startup. Deploy the last release tag instead; the repo file stays as-is.
VERSION=$(grep -o '"Version": "[^"]*"' Info.json | cut -d'"' -f4)
if ! [[ "$VERSION" =~ ^[^.]*[0-9][^.]*(\.[^.]*[0-9][^.]*)*$ ]]; then
  VERSION=$(git describe --tags --abbrev=0 --match 'v[0-9]*' | sed 's/^v//')
  echo "Info.json Version is non-numeric; deploying as $VERSION"
fi
jq --arg v "$VERSION" '.Version = $v' Info.json > "$MODS_DIR/Info.json"

cmp -s "Topaz/bin/$CONFIG/Topaz.dll" "$MODS_DIR/Topaz.dll" || { echo "ERROR: deployed dll does not match build output" >&2; exit 1; }
grep -q "\"Version\": \"$VERSION\"" "$MODS_DIR/Info.json" || { echo "ERROR: deployed Info.json does not carry Version $VERSION" >&2; exit 1; }

echo "Deployed $(grep -o '"Version": "[^"]*"' "$MODS_DIR/Info.json") to $MODS_DIR"
