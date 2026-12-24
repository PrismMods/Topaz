# Sourced by deploy.sh and release.sh, run from the repo root: the files each build ships.

# PrismLib.UI is an ordinary dependency: without it the mod fails to load its update toast.
# PrismLib.bundle is the shared half, under a name no loader picks up as a DLL. PrismBootstrap installs
# it when it is newer than the shared copy, so a first launch needs no network.
stage_files() {
    mkdir -p "$1/Resources"
    cp lib/PrismLib.UI.dll lib/Facet.0.2.dll "$1/"
    cp lib/PrismLib.dll "$1/PrismLib.bundle"
    cp Topaz/Resources/TopazSymbols.ttf Topaz/Resources/TopazSymbols-LICENSE.txt "$1/Resources/"
}

# stage_umm <mods root> <config>, stage_ml <game folder> <config>
stage_umm() { stage_files "$1/Topaz"; cp "Topaz/bin/$2/Topaz.dll" Info.json "$1/Topaz/"; }
# MelonLoader and PrismLib's SyncUi find PrismLib.UI and Facet only in this exact folder, below a
# manifest.json: see Libs in PrismModHost.cs. PrismLib's tools/check-mlzip.sh tests a zip for it.
stage_ml() {
    local files="$1/Mods/TopazFiles" libs="$1/Mods/TopazFiles/Runtime/versions/UserLibs"
    stage_files "$files"
    mkdir -p "$libs"
    mv "$files"/*.dll "$libs/"
    echo '{ "name": "Topaz" }' > "$files/manifest.json"
    cp "Topaz/bin/ml/$2/Topaz.dll" "$1/Mods/"
}
