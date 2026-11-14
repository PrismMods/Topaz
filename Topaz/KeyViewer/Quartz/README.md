# Quartz's key viewer runtime (mirrored)

This folder is a copy of Quartz's key viewer runtime: the layout model, renderer, CSS, JavaScript
runtime, rain, DM Note import/export and `KvStore`. It mirrors Quartz's `Quartz/` project folder
path for path, so `Features/KeyViewer/Layout/KvDocument.cs` here is `Quartz/Features/KeyViewer/Layout/KvDocument.cs`
there.

**Licence.** GPL-3.0, like Quartz and Topaz. The code is by koren, square3ang and sbrothers7; see
Topaz's `THIRD-PARTY-NOTICES.md`. `Features/KeyViewer/libs/THIRD-PARTY-NOTICES.md` covers the
vendored Jint, Acornima and System.Runtime.CompilerServices.Unsafe DLLs.

**Do not edit these files.** Only `tools/mirror-quartz-kv.py` writes here. It copies each file listed
in `MIRROR.txt` from Quartz's committed HEAD and applies fixed transforms: a provenance header, the
usings and nullable context Quartz's project gives the file, the namespace root `Quartz` → `TopazKv`
(outside string literals and comments), and the patches declared in `MIRROR.txt`. A change to a
mirrored file is a declared patch there: an exact old string, its replacement and a reason.

Topaz-only behaviour lives beside this folder, never in it: `../Extras` holds Topaz's partial files of
mirrored partial classes, and `../Shim` stands in for the Quartz services the mirror calls.

**Resync** (from the repo root; `QUARTZ=<path>` if Quartz is not at `../Quartz/Quartz-facet`):

```bash
python3 -I tools/mirror-quartz-kv.py --check   # "drift"/"patch-miss" lines, "upstream-changed" warnings, then "clean"
python3 -I tools/mirror-quartz-kv.py sync      # copy + transform from Quartz's HEAD; MIRROR.txt's base moves to it
python3 -I tools/mirror-quartz-kv.py --self-test
```

`sync` refuses a file that mentions Harmony, a patch whose old string no longer matches exactly once,
a vendored DLL whose sha256 differs from its `lib` pin, and a `SixLabors.ImageSharp` version that
differs between Quartz's and Topaz's projects. Update a pin on purpose, together with the csproj.
