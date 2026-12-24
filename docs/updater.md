# Self-Updater

## Self-updater (`Util/UpdateChecker.cs` + `UI/UpdatePopup.cs`)

UMMCompat doesn't run UMM's own updater, so the mod updates itself. `UpdateChecker.Begin(modEntry)` (from `TryEagerInit`) fetches `Repository.json` (the URL comes from Info.json's `Repository` field, kept current by `release.sh`). A newer `Releases[0].Version` shows `UpdatePopup` with three buttons: **Update now (requires restart)**, **Manual update** (opens the releases page derived from `DownloadUrl`), and **Later**.

"Update now" downloads the release zip and extracts the `Topaz/` payload over every existing install dir, running copy last, dll last within each (UMM watches it for hot reload). Persistent data survives by construction: the zip carries only the payload and nothing is deleted, and `MainClass.PersistNow()` flushes settings/counts first. On success the primary button becomes **Close**.

**Two builds, two zips.** `Topaz.zip` is the UMM build, `ML-Topaz.zip` the MelonLoader one (`Mods/Topaz.dll` and `Mods/TopazFiles/`, unpacked into the game folder). `Util/ReleaseAsset.cs` picks by `PrismModHost.AssetPrefix` and decides where each entry goes; `Topaz.Tests` covers it. The MelonLoader zip's name must never start with `Topaz` or `Bismuth`: versions up to 1.4.1 take the first zip that does and would unpack it into a UMM folder. A release without `ML-Topaz.zip` is no update for the MelonLoader build. `Repository.json` is UMM's feed and names only `Topaz.zip`.

The MelonLoader build takes only the zip's `Mods/`, so nothing in a release can reach the player's files in `UserData/Topaz`, and it skips the dual-install handling below.

**Dual-install handling.** Native UMM loads from `<game>/Mods/Topaz`, MelonLoader+UMMCompat from `<game>/UMMMods/Topaz`. When both exist (and `Settings.IgnoreDuplicateInstall` is unset), `DuplicateInstallPopup` asks which loader is in use and offers to delete the unused copy. Deleting the _running_ copy first flushes and carries `Settings.xml`/`keycounts.txt`/`TopazAttempts.txt` to the kept dir. The version check runs after the prompt resolves.

**From Bismuth (`Util/FromBismuth.cs`).** Topaz was called Bismuth up to 1.3.x, and those builds can only unpack a zip with a `Bismuth/` root. Topaz 1.4.0 is their way over: its release also has `Bismuth.zip`, the same payload under the old name, and from 1.4.0 on the updater takes `Topaz.zip`. So later releases need only `Topaz.zip`, as long as these two stay:
- **The 1.4.0 release and its `Bismuth.zip`, for Bismuth 1.3.4 to 1.3.6.** They skip releases without a `Bismuth*.zip`, but look only at the newest 30, pre-releases included. When 1.4.0 is about to leave those 30, attach a `Bismuth.zip` to a newer release (the payload in a `Bismuth/` folder) if people still run them.
- **The first entry of `Repository.json`, for Bismuth 1.3.3 and older.** They install the first `DownloadUrl` whatever its `Id`. UMM's own updater matches by `Id`, so it uses the `Topaz` entry.

Never create another repository named `PrismMods/Bismuth`: those builds reach this one through GitHub's redirect from that name.

A 1.x install that updates through it runs Topaz from `<loader>/Bismuth`, so install detection accepts that folder when its Info.json says `Topaz`. `FromBismuth.Run` (before settings load, every launch) then:
- renames `BismuthAttempts.txt` to `TopazAttempts.txt` and drops the old `Bismuth.dll`, `BismuthLog.txt` and `BismuthSymbols` font;
- when a real Bismuth install (Info.json `Id: Bismuth`) sits beside this one, copies its user files in if this install has no `Settings.xml` yet, and renames its Info.json to `Info.json.retired` so UMM stops loading it. The retired folder is deleted on a later launch, once Bismuth is no longer running.

### MelonLoader/UMMCompat landmines (all hit while building this)

1. **`modEntry.Info.Repository` is not populated** from Info.json — the checker has a hardcoded fallback URL.
2. **UnityWebRequest coroutines silently never resume** — no timeout, no error, no completion. Networking runs on the ThreadPool, results drained by `Update()` under a lock.
3. **Child processes inherit `DYLD_INSERT_LIBRARIES`** (MelonLoader's arm64 bootstrap dylib), which dyld refuses to load into arm64e system binaries — curl dies with exit 134. `CurlFetch` strips `DYLD_*`/`LD_PRELOAD` from the child env. Applies to ANY `Process.Start` from the mod.
4. **`JsonUtility.FromJson` silently returned nothing** for Repository.json — the two fields are parsed with regexes instead.

Transport order: curl subprocess (macOS / Win10+ / Linux) → .NET `WebClient` fallback (TLS 1.2 forced via `ServicePointManager`). Every stage logs to TopazLog (`Update check: …`, `Update worker: …`).

### Popup canvases: sortingOrder is signed 16-bit

`Canvas.sortingOrder` wraps beyond 32767 (35000 became −30536 and rendered _under_ the settings panel). Layering: the position editor 29500 < settings panel 32000 < LogViewer 32500 < UpdatePopup 32600 < DuplicateInstallPopup 32601. Never exceed 32767.

