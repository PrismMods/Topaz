#!/bin/bash
# Build a GitHub release zip and bump every version field that needs to stay in sync.
# Usage: ./release.sh <version>           e.g. ./release.sh 1.0.1
#        ./release.sh modlist [version]   list the published release on modlist.org
#
# After this finishes:
#   1. Commit + push the version bumps so the raw Repository.json updates.
#   2. git tag v<version> && git push --tags
#   3. Create the GitHub release at tag v<version> and upload the produced zip.
#      UMM's in-game updater will then see the new version.
#   4. ./release.sh modlist

set -e

if [ -z "$1" ]; then
    echo "Usage: $0 <version>   (e.g. $0 1.0.1)" >&2
    exit 1
fi

# modlist.org stores a link to the GitHub zip, so listing a version is a step of its own, run once
# the release is up. Its changelog is the GitHub release's notes.
if [ "$1" = modlist ]; then
    VERSION="${2:-$(cat VERSION.txt)}"
    URL="https://github.com/PrismMods/Topaz/releases/download/v$VERSION/Topaz.zip"
    command -v modlist > /dev/null || { echo "The modlist command is missing: cargo install modlist, then modlist auth login." >&2; exit 1; }
    [[ "$VERSION" != *-* ]] || { echo "v$VERSION is a pre-release and Topaz's listing has only a stable branch; nothing was listed." >&2; exit 1; }
    curl -fsLI -o /dev/null "$URL" || { echo "$URL does not download yet: publish the GitHub release first." >&2; exit 1; }
    NOTES=$(gh release view "v$VERSION" -R PrismMods/Topaz --json body -q .body)
    modlist version create "topaz@$VERSION" --branch stable --game-version "3.3.0+" \
        --file "umm=$URL" --changelog-file - <<< "$NOTES"
    exit
fi

# The PrismLib bootstrap sources Topaz/Util vendors must match PrismLib's (PRISMLIB_ROOT, default
# ../PrismLib beside this repo; skipped when that checkout is absent).
PRISMLIB_ROOT="${PRISMLIB_ROOT:-$(dirname "$0")/../PrismLib}"
if [ -x "$PRISMLIB_ROOT/tools/check-vendored.sh" ]; then
    "$PRISMLIB_ROOT/tools/check-vendored.sh" "$(dirname "$0")"/Topaz/Util/{PrismBootstrap,PrismModHost}.cs \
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
# Only Topaz's entry. The first one stays on Bismuth.zip of 1.4.0: Bismuth 1.3.3 and older install whatever comes first,
# and can only unpack a Bismuth/ root (docs/updater.md).
jq --arg v "$VERSION" --arg url "$DOWNLOAD_URL" \
    '(.Releases[] | select(.Id == "Topaz")) |= (.Version = $v | .DownloadUrl = $url)' \
    Repository.json > Repository.json.tmp && mv Repository.json.tmp Repository.json

# Build. ADOFAI_MANAGED / GAME_ROOT override the csproj's macOS paths (release-linux.sh sets them).
PROPS=()
[ -n "$ADOFAI_MANAGED" ] && PROPS+=("-p:AdofaiManaged=$ADOFAI_MANAGED")
[ -n "$GAME_ROOT" ] && PROPS+=("-p:GameRoot=$GAME_ROOT")
# Release: optimised, and DEBUG-only self-test code is left out of the shipped dll.
BUILD_LOG=$(dotnet build Topaz/Topaz.csproj -c Release "${PROPS[@]}" 2>&1) || true
# Never zip a stale dll: gate on the summary as well as the exit status.
if ! grep -q " 0 Error(s)" <<<"$BUILD_LOG"; then
    grep -E "error|Error" <<<"$BUILD_LOG" >&2
    echo "Build failed; nothing was packaged." >&2
    exit 1
fi

# Stage the UMM payload (single Topaz/ folder at the zip root).
STAGE=$(mktemp -d)
trap 'rm -rf "$STAGE"' EXIT
mkdir -p "$STAGE/Topaz/Resources"
cp Topaz/bin/Release/Topaz.dll "$STAGE/Topaz/"
# Ships with the mod: PrismLib.UI is an ordinary dependency (the UI half needs no shared
# instance). Leaving it out makes the released build fail to load its update toast.
cp lib/PrismLib.UI.dll lib/Facet.0.2.dll "$STAGE/Topaz/"
# The shared half, under a name no loader picks up as a DLL. PrismBootstrap installs it when it is
# newer than the shared copy, so a first launch needs no network.
cp lib/PrismLib.dll "$STAGE/Topaz/PrismLib.bundle"
cp Info.json "$STAGE/Topaz/"
cp Topaz/Resources/TopazSymbols.ttf Topaz/Resources/TopazSymbols-LICENSE.txt "$STAGE/Topaz/Resources/"

rm -f "$ZIP_NAME"
if command -v zip > /dev/null; then
    (cd "$STAGE" && zip -qr "$ZIP_NAME" Topaz)
else
    (cd "$STAGE" && python3 -m zipfile -c "$ZIP_NAME" Topaz)
fi
mv "$STAGE/$ZIP_NAME" .

echo "Built $ZIP_NAME"
echo "Next steps:"
echo "  git commit -am 'v$VERSION' && git push"
echo "  git tag v$VERSION && git push --tags"
echo "  gh release create v$VERSION $ZIP_NAME --title 'v$VERSION' --notes-file -"
echo "  ./release.sh modlist $VERSION"
