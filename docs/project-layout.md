# Project Layout

## Files

Sources live in subfolders under `Topaz/`. Several classes are split into `partial`s; each part is a separate file. Folder map:

```text
Topaz/
├── MainClass.cs              UMM entry point — loads settings, creates Overlay + KeyViewer, wires GUI callbacks
├── Startup.cs                Early-init hooks (font preload, etc.)
├── KeyViewer/
│   ├── KeyViewer.cs          partial: class shell, state fields, internal cell/column types, lifecycle
│   ├── KeyViewer.Build.cs    partial: BuildLayout / BuildPresetPanel / cell + layer construction
│   ├── KeyViewer.Rain.cs     partial: per-frame Update, StartRainColumn / StopRainColumn
│   ├── KeyViewer.Sprites.cs  partial: rain shadow body sprites + shadow tip texture + gradient texture
│   ├── KeyViewer.Keys.cs     partial: TryParseKey + GetDisplayName
│   ├── RoundedRectGraphic.cs Procedural rounded-rect MaskableGraphic — fill, border ring, AA fringe
│   └── KeyLimiter.cs         Harmony patches limiting input to active preset keys (sync + async/SkyHook paths)
├── Overlay/
│   ├── Overlay.cs            partial: class shell, state, lifecycle (Awake/OnDestroy/scene hooks), helpers
│   ├── Overlay.Build.cs      partial: UGUI tree construction (canvas, containers, rows, combo, FPS, judgements)
│   ├── Overlay.Update.cs     partial: per-frame Update + UpdateDisplay
│   ├── Overlay.Game.cs       partial: OnAttempt, OnLevelStart, OnLevelEnd, ShowEmpty, SetFont, ResetAttempts
│   ├── Overlay.Apply.cs      partial: ApplySettings, PlaceRows, Attach, ShowOrHideElements, ApplyLevelNameTransform
│   └── ColorGradient.cs      `ColorGradient` / `ColorStop` types + `Evaluate(t)`
├── Settings/
│   └── Settings.cs           All serialized mod settings + gradient/preset defaults
├── Patches/
│   ├── Patches.cs            HarmonyX prefix/postfix patches for overlay/judgement/UI hooks
│   └── Optimizations.cs      Performance tweak patches (texture, physics, DOTween, etc.)
├── UI/                       The menu and the on-screen editors (see ui-shell.md)
│   ├── Menu/                 The menu on PrismLib's suite shell: TopazMenu (host, hub), Pages*.cs (one method per page), Icons
│   ├── UICore.cs             Settings, fonts, accent and apply path shared by the menu and the editors; the Alt+T hotkey
│   ├── Theme.cs              Color palette, accent and font of the uGUI pieces, pushed into PrismLib's tokens
│   ├── UIBuilder.cs          The uGUI pieces the popups and editors are built from (+ UIBuilder.Handlers.cs: hover, click)
│   ├── LocationEditor.cs     The position editor's overlay targets, and LocHandle (drag, scale, rotate, snapping) with its undo
│   ├── GameUiEditor.cs       The on-screen position editor: its layers, and the game HUD's handles
│   ├── EditorPanel.cs        The editor's Facet card: the picked element's name, typed place/size/rotation, reset, undo, done
│   ├── UpdatePopup.cs        "Update available" popup, a plain notice, DuplicateInstallPopup (Mods/ vs UMMMods/ resolution)
│   └── Pages/                KeyTokens (key names), PageMisc (the update status texts)
└── Util/
    ├── AttemptsStore.cs      Persists per-level attempt counts to `TopazAttempts.txt`
    ├── TopazLog.cs         File-based session logger → `TopazLog.txt`
    ├── FontLoader.cs         Font scan (bundle + loose .ttf/.otf in Fonts/) → FontEntry list; lazy TMP_FontAsset (dynamic SDF, weight table); family/weight linking; name matching
    ├── GameFontApplier.cs    Repaints ALL game text with the chosen font: legacy Text + 3D TextMesh via shadows, game TMP swapped in place; sweeps, apply, restore
    ├── GameFontApplier.Rules.cs  partial: bold/weight/fit decisions per element (titles, credits, CLS, per-element weights)
    ├── GameFontApplier.Scope.cs  partial: what a sweep skips — editor UI, Topaz's own panel, other mods' roots
    ├── GameTextShadow.cs     Per-legacy-Text shadow renderer: hides the original, mirrors it into a TMP child (FitMode, strip-size, bold-label lines, collapse-newlines, no-wrap, explicit drop shadow)
    ├── GameTextMeshShadow.cs Same idea for 3D `TextMesh` (world-space) — TMP child matched to the mesh's world size
    ├── TmpShadow.cs          TMP drop-shadow component — drives the SDF underlay (legacy Shadow doesn't affect TMP)
    ├── GameUiLayout.cs       Game-HUD layout overrides: wrapper transforms over scrUIController elements + per-element visibility + error meter UpdateLayout override
    ├── GameProbe.cs          Runtime inspector (Misc → Debug): dump texts/images/assets/components filtered by substring
    ├── Tweaks.cs             "Tweaks" tab support — AutoPauseKeyCode() injected into scnEditor.Update by a transpiler
    ├── DmNotePreset.cs       DM Note preset.json ↔ KeyViewerPreset (import clusters dx/dy into rows, export replays the row math); files in <mod>/DmNote/
    └── UpdateChecker.cs      Self-updater: Repository.json check, zip download/install, duplicate-install resolution
```

Pages are listed by `TopazMenu`'s adapter and built each time they open, one method per page in `UI/Menu/Pages*.cs`.


