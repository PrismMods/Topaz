<div align="center">

  English | [한국어](README_kr.md)
  
  # Topaz

  An overlay / QoL mod for **A Dance of Fire and Ice** (3.3 and later) — the lite version of **Quartz**.
  
  [![Latest Release](https://img.shields.io/github/v/release/PrismMods/Topaz?include_prereleases&sort=date&label=release&logo=github&style=flat-square)](https://github.com/PrismMods/Topaz/releases/latest)
  [![Downloads](https://img.shields.io/github/downloads/PrismMods/Topaz/total?style=flat-square&logo=github&label=downloads)](https://github.com/PrismMods/Topaz/releases)
</div>
<br>

- Configurable in-game stats overlays: progress, accuracy, x-accuracy, BPM, tile BPM, timing scale, judgements, combo, attempts, FPS
- Customizable key viewer: key rain, ghost keys, hand/foot presets, and per-key & total press counts
- Key limiter and chatter blocker
- Custom fonts for the whole game — restyle the game's own text (menus, HUD, level titles) and the mod's own UI. The download ships no fonts: install a font pack from Appearance → Font packs, or drop your own `.ttf`/`.otf` into `…/Topaz/Fonts/` and pick it in the settings
- Game UI editor: move, scale, hide, or re-weight individual game HUD elements (death %, congrats, countdown, hit error meter, autoplay text, …)
- Hide-UI toggles: (HUD, hit error meter, autoplay text/icon, no-fail, difficulty selector, judgement texts, song title, alpha/beta build text)
- Performance optimizations and QoL tools: in-game log viewer and one-click reload

On ADOFAI 2.9.8, use [Topaz 1.3.6](https://github.com/PrismMods/Topaz/releases/tag/v1.3.6): the newer menu needs 3.3 or later.

Tested Environments:

- macOS 26.5, ADOFAI v3.4.0
- Arch Linux, kernel 7.0, ADOFAI v3.4.0

## Install

1. Make sure Topaz is enabled in the in-game UMM menu.
2. Download the latest `Topaz.zip` from [Releases](https://github.com/QuartzTeam/Topaz/releases).
3. Extract into `…/A Dance of Fire and Ice/Mods/`.
4. Launch and toggle **Topaz** on in the mods menu.

### If you are using MelonLoader

*On macOS and Linux, [Celestine Client](https://github.com/sbrothers7/CelestineClient/releases/latest) installs MelonLoader and UMMBridge for you. Then start at step 2.*

1. Install the [UMMBridge](https://github.com/modlist-org/UMMBridge/releases/latest) plugin. On Windows, the [install guide](https://prismmods.github.io/topaz/docs/install/) has the steps.
2. Extract into `…/A Dance of Fire and Ice/UMMMods/`.

## Good to know

- **Unofficial.** Topaz isn't made by or affiliated with 7th Beat Games.
- **Stability.** Mods and mod loaders can crash the game or make it unstable. After the game updates, uninstall your mod loader, then install it again once your mods support the new version.
- **Major AI use.** AI tools wrote much of this project's code and documentation. People direct, review and test the work.

See [REFERENCE.md](REFERENCE.md) for the developer reference.
