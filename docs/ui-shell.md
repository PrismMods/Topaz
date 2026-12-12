# The menu (UI/)

Topaz's settings live in one menu, built on PrismLib's suite shell and wearing Celestine's look. The uGUI panel it
replaced was removed in December 2026.

## Pieces

- `UI/Menu/TopazMenu.cs`: the host, the shell's adapter and the hub.
- `UI/Menu/Pages*.cs`: one method per page, over Facet's controls. `Pages.KeyViewer.cs` holds the preset editor.
- `UI/Menu/Icons.cs`: the rail's pictograms, drawn in code.
- `UI/UICore.cs`: what the menu and the on-screen editors share: the settings, the loaded fonts, the accent, how a change
  is applied, and the hotkey.
- `UI/UIBuilder.cs`, `UIBuilder.Handlers.cs`, `Theme.cs`: the uGUI pieces left for the update popups and the on-screen
  editor's handles (`LocationEditor`, `GameUiEditor`). `EditorPanel` is that editor's Facet card.

## Rules

- **Doors.** The shell is newer than some PrismLib.UI copies another mod may have loaded first, so only `PrismBridge`'s
  NoInlining methods name `TopazMenu`. When one throws there is no menu for the rest of the session, and Alt + T shows a
  popup asking the player to update their other Prism mods.
- **A switch with settings under it stands before its label** (a page header, a row that opens a page, a group); a plain
  switch stays at the row's end.
- **Labels are `Loc` keys.** Help text keeps the line breaks its Korean entry is keyed by and is joined into one paragraph.
- **One apply path.** A change runs `UICore.OnSettingsChanged`, wired in `MainClass.BuildUI` to the overlay, the key viewer
  and the key limiter. A change to a key viewer's layout also runs `UICore.OnKeyViewerRebuild`.
- **Reloads.** `MainClass.DoForceReload` (language, font packs, profile load) relabels the menu through
  `PrismBridge.RelabelMenu`.
- **Key capture** goes through `KeyCaptureService`. A waiting key ignores the left mouse button, so a click can pick the
  next one; a key's own page binds the left button through Facet's prompt.
- **Keys and the wheel** stay out of the game while the menu is open (PrismLib's `InputGate`), as "Block game inputs while
  menu is open" says.

## Hotkey

**Alt + T** (`UICore.HandleUpdate`) toggles the hub through `PrismBridge.ToggleMenu`. Letters under Option are read through
`PrismBridge.KeyDown`, because Unity's `Input` drops some of them on macOS.

## Master switch

"Mod enabled" under the sidebar drives `Settings.ModEnabled` (persisted) and flips `MainClass.EnableFeatures()` /
`DisableFeatures()`.
