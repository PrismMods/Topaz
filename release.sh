#!/bin/bash
# Build the GitHub release zips, Topaz.zip for UMM and ML-Topaz.zip for MelonLoader, and bump every
# version field that needs to stay in sync.
# Usage: ./release.sh <version>           e.g. ./release.sh 1.0.1
#        ./release.sh modlist [version]   list the published release on modlist.org
#
# After this finishes:
#   1. Commit + push the version bumps so the raw Repository.json updates.
#   2. git tag v<version> && git push --tags
#   3. Create the GitHub release at tag v<version> and upload both zips.
#      UMM's in-game updater will then see the new version.
#   4. ./release.sh modlist

set -e
source "$(dirname "$0")/tools/payload.sh"

if [ -z "$1" ]; then
    echo "Usage: $0 <version>   (e.g. $0 1.0.1)" >&2
    exit 1
fi

# modlist.org stores a link to the GitHub zip, so listing a version is a step of its own, run once
# the release is up. Its changelog is the GitHub release's notes.
if [ "$1" = modlist ]; then
    VERSION="${2:-$(cat VERSION.txt)}"
    URL="https://github.com/PrismMods/Topaz/releases/download/v$VERSION/Topaz.zip"
    ML_URL="${URL%/*}/ML-Topaz.zip"
    command -v modlist > /dev/null || { echo "The modlist command is missing: cargo install modlist, then modlist auth login." >&2; exit 1; }
    [[ "$VERSION" != *-* ]] || { echo "v$VERSION is a pre-release and Topaz's listing has only a stable branch; nothing was listed." >&2; exit 1; }
    downloads() { curl -fsLI -o /dev/null "$1"; }
    downloads "$URL" || { echo "$URL does not download yet: publish the GitHub release first." >&2; exit 1; }
    FILES=(--file "umm=$URL")
    if downloads "$ML_URL"; then FILES+=(--file "melonloader=$ML_URL"); else echo "v$VERSION has no MelonLoader zip: listing the UMM one alone." >&2; fi
    NOTES=$(gh release view "v$VERSION" -R PrismMods/Topaz --json body -q .body)
    modlist version create "topaz@$VERSION" --branch stable --game-version "3.3.0+" \
        "${FILES[@]}" --changelog-file - <<< "$NOTES"
    exit
fi

# The PrismLib bootstrap sources Topaz/Util vendors must match PrismLib's (PRISMLIB_ROOT, default
# ../PrismLib beside this repo; skipped when that checkout is absent).
PRISMLIB_ROOT="${PRISMLIB_ROOT:-$(dirname "$0")/../PrismLib}"
if [ -x "$PRISMLIB_ROOT/tools/check-vendored.sh" ]; then
    "$PRISMLIB_ROOT/tools/check-vendored.sh" "$(dirname "$0")"/Topaz/Util/{PrismBootstrap,PrismSettingRows,PrismShortcut,PrismModHost}.cs \
        || { echo "FAIL: copy $PRISMLIB_ROOT/bootstrap/ over the STALE Topaz/Util files" >&2; exit 1; }
fi

VERSION="$1"
REPO="PrismMods/Topaz"
ZIP_NAME="Topaz.zip"
DOWNLOAD_URL="https://github.com/$REPO/releases/download/v$VERSION/$ZIP_NAME"

# Ship, and build against, the latest PUBLISHED PrismLib — not whatever dev.sh left in lib/. A
# build that needs an unreleased PrismLib API fails here, before anything is bumped: release
# PrismLib first.
lib/update-prismlib.sh
# Checked before anything is bumped: the zip ships Facet beside PrismLib.UI, and the feed may not carry it yet.
[ -f lib/Facet.0.2.dll ] || { echo "lib/Facet.0.2.dll is missing: the PrismLib feed has no Facet yet (on a dev machine PrismLib's ./dev.sh puts one here). Nothing was bumped." >&2; exit 1; }

# Bump version fields in-place.
echo "$VERSION" > VERSION.txt
jq --arg v "$VERSION" '.Version = $v' Info.json > Info.json.tmp && mv Info.json.tmp Info.json
sed -i.bak -E "s/(MelonInfo\(typeof\(Topaz\.LoaderMl\), \"Topaz\", )\"[^\"]*\"/\1\"$VERSION\"/" Topaz/LoaderMl.cs && rm Topaz/LoaderMl.cs.bak
# Only Topaz's entry. The first one stays on Bismuth.zip of 1.4.0: Bismuth 1.3.3 and older install whatever comes first,
# and can only unpack a Bismuth/ root (docs/updater.md).
jq --arg v "$VERSION" --arg url "$DOWNLOAD_URL" \
    '(.Releases[] | select(.Id == "Topaz")) |= (.Version = $v | .DownloadUrl = $url)' \
    Repository.json > Repository.json.tmp && mv Repository.json.tmp Repository.json

# Build. ADOFAI_MANAGED / GAME_ROOT / MELON_DLL override the csproj's macOS paths, and UMM_ONLY leaves out
# the MelonLoader build (release-linux.sh sets them).
PROPS=()
[ -n "$ADOFAI_MANAGED" ] && PROPS+=("-p:AdofaiManaged=$ADOFAI_MANAGED")
[ -n "$GAME_ROOT" ] && PROPS+=("-p:GameRoot=$GAME_ROOT")
[ -n "$MELON_DLL" ] && PROPS+=("-p:MelonDll=$MELON_DLL")
# Release: optimised, and DEBUG-only self-test code is left out of the shipped dll.
TARGETS="ML UMM"; [ -n "$UMM_ONLY" ] && TARGETS=UMM
for T in $TARGETS; do
    BUILD_LOG=$(dotnet build Topaz/Topaz.csproj -c Release -p:LoaderTarget=$T "${PROPS[@]}" 2>&1) || true
    # Never zip a stale dll: gate on the summary as well as the exit status.
    if ! grep -q " 0 Error(s)" <<<"$BUILD_LOG"; then
        grep -E "error|Error" <<<"$BUILD_LOG" >&2
        echo "The $T build failed; nothing was packaged." >&2
        exit 1
    fi
done

# A zip with the wrong DLL in it would not load at all, and the updater goes by MelonInfo's version.
# A 10-character version is stored behind a length byte that is a newline, which grep would stop at.
has() { LC_ALL=C tr '\n' '.' < "$1" | LC_ALL=C grep -aqE "$2"; }
UMM_DLL=Topaz/bin/Release/Topaz.dll ML_DLL=Topaz/bin/ml/Release/Topaz.dll
has $UMM_DLL UnityModManager && ! has $UMM_DLL MelonLoader || { echo "FAIL: $UMM_DLL is not the UMM build" >&2; exit 1; }
if [ -z "$UMM_ONLY" ]; then
    has $ML_DLL MelonLoader && ! has $ML_DLL UnityModManager || { echo "FAIL: $ML_DLL is not the MelonLoader build" >&2; exit 1; }
    has $ML_DLL "Topaz.${VERSION//./\\.}.PrismMods" || { echo "FAIL: LoaderMl.cs's MelonInfo does not say $VERSION" >&2; exit 1; }
fi

STAGE=$(mktemp -d)
trap 'rm -rf "$STAGE"' EXIT
# pack <zip> <its top folder>, from "$STAGE/<zip>.d"
pack() {
    rm -f "$1"
    if command -v zip > /dev/null; then
        (cd "$STAGE/$1.d" && zip -qr "../$1" "$2")
    else
        (cd "$STAGE/$1.d" && python3 -m zipfile -c "../$1" "$2")
    fi
    mv "$STAGE/$1" .
    ZIPS="$ZIPS $1"
    echo "Built $1"
}
stage_umm "$STAGE/$ZIP_NAME.d" Release
pack "$ZIP_NAME" Topaz
if [ -z "$UMM_ONLY" ]; then
    stage_ml "$STAGE/ML-$ZIP_NAME.d" Release
    pack "ML-$ZIP_NAME" Mods
fi

echo "Next steps:"
echo "  git commit -am 'v$VERSION' && git push"
echo "  git tag v$VERSION && git push --tags"
echo "  gh release create v$VERSION$ZIPS --title 'v$VERSION' --notes-file -"
echo "  ./release.sh modlist $VERSION"
