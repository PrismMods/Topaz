using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using C = Facet.Controls;

namespace Topaz.UI.Menu
{
    internal static partial class Pages
    {
        // ── Appearance ───────────────────────────────────────────────────

        private static void Appearance(VisualElement p)
        {
            Page(p, "Appearance");
            var c = Card(p, "Language");
            // A force reload rebuilds every panel, and relabels this one, in the new language.
            C.Dropdown(c, "Language", Bind(() => Mathf.Clamp(S.PanelLanguage, 0, 2), v => S.PanelLanguage = v,
                       () => { Apply(); MainClass.RequestForceReload(); }), o => o.Items = new[] { "Follow game", "English", "한국어" });
            TopazMenu.Shell.ScaleRow(c, "UI scale", Bind(() => S.UiScale, UICore.ApplyScale), 0.5f, 2f, 0.05f);

            c = Card(p, "Accent");
            C.Colour(c, "Accent color", Bind(() => new Color(S.UiAccentR, S.UiAccentG, S.UiAccentB, 1f),
                     UICore.ApplyAccent, () => { Apply(); TopazMenu.Dress(); }));
            Toggle(c, "Apply accent as theme color", () => S.AccentAsTheme, v => S.AccentAsTheme = v);

            c = Card(p, "Font");
            Toggle(c, "Include system fonts", () => S.IncludeSystemFonts, v => S.IncludeSystemFonts = v, then: () => { Apply(); MainClass.RequestForceReload(); });
            C.SubPage(c, "Font packs", FontPacksPage);

            ProfileList(Card(p, "Profiles"));
        }

        private static string _profile = "", _profileError;
        private static int _profiles;   // grows when the list on disk or the active one may have changed

        private static void ProfileList(VisualElement c)
        {
            C.Live(c, () => _profiles, box =>
            {
                foreach (var name in Profiles.BuiltIn.Concat(Profiles.ListSaved()))
                {
                    string n = name;
                    var row = Item(box, n);
                    if (S.ActiveProfile == n) C.MarkActive(row, Loc.T("Active"));
                    Facet.Ui.Btn(row, "Load", () => Profiled(Profiles.Load(n, out string e), e, reload: true));
                    if (!Profiles.IsBuiltIn(n)) C.Hook(Facet.Ui.Btn(row, "Delete", () => Profiled(Profiles.Delete(n, out string e), e)), o => o.Id = "delete-" + n);
                }
                if (_profileError != null) Note(box, _profileError);
            });
            C.Text(c, "New profile name", Facet.Bind.To(() => _profile, v => _profile = v), o => o.Undoable = false);
            Button(c, "Save current settings as profile", () =>
            {
                bool ok = Profiles.SaveCurrent(_profile, out string e);
                if (ok) _profile = "";
                Profiled(ok, e);
            }, "Save");
            Button(c, "Rescan profiles folder", () => _profiles++, "Rescan");
            Button(c, "Open profiles folder", () => OsShell.OpenFolder(Profiles.ProfilesDir()));
        }

        private static void Profiled(bool ok, string error, bool reload = false)
        {
            _profileError = ok ? null : error;
            _profiles++;
            // A profile can swap fonts, language and every preset: the same reload the uGUI panel's load ends in.
            if (ok && reload) { Apply(); MainClass.RequestForceReload(); }
        }

        private static void FontPacksPage(VisualElement b)
        {
            if (FontPacks.Status == FontPacks.State.Idle) FontPacks.Refresh();
            Note(b, "Topaz ships without fonts to keep the download small.\n"
                  + "Install a pack here, or drop your own .ttf/.otf files\n"
                  + "into the mod's Fonts folder.");
            var c = Card(b, null);
            // Polled: the download reports from its own thread through plain fields.
            C.Live(c, () => FontPacks.Status + "|" + FontPacks.Busy + "|" + FontPacks.Available.Count + "|" + FontPacks.Errors.Count
                            + "|" + string.Join(",", FontPacks.Available.Where(x => FontPacks.IsInstalled(x.Id)).Select(x => x.Id)), box =>
            {
                if (FontPacks.Status == FontPacks.State.Loading) Note(box, "Loading…");
                if (FontPacks.Status == FontPacks.State.Failed) Note(box, Loc.T("Couldn't reach the font list: ") + FontPacks.StatusMessage);
                if (FontPacks.Status != FontPacks.State.Ready) return;
                if (FontPacks.Available.Count == 0) Note(box, "No packs listed.");
                foreach (var pack in FontPacks.Available)
                {
                    var k = pack;
                    bool installed = FontPacks.IsInstalled(k.Id);
                    string note = FontPacks.Errors.TryGetValue(k.Id, out string err) ? Loc.T("Failed: ") + err
                                : string.IsNullOrEmpty(k.Size) ? k.Note : k.Note + "  ·  " + k.Size;
                    var row = Item(box, k.Name, note);
                    if (FontPacks.Busy == k.Id) Facet.Ui.Muted(row, "Installing…");
                    else if (FontPacks.Busy != null) { if (installed) Facet.Ui.Muted(row, "Already installed"); }
                    else if (installed) Facet.Ui.Btn(row, "Remove", () => FontPacks.Remove(k.Id, out _));
                    else Facet.Ui.Btn(row, "Install", () => FontPacks.Install(k));
                }
            });
            Button(c, "Refresh list", FontPacks.Refresh, "Refresh");
            Button(c, "Open Fonts folder", () => OsShell.OpenFolder(FontPacks.FontsDir));
        }

        // ── Misc ─────────────────────────────────────────────────────────

        private static void TweaksPage(VisualElement p)
        {
            Page(p, "Tweaks");
            var c = Card(p, "Custom levels");
            Slider(c, "Preview volume %", 0f, 100f, () => S.ClsPreviewVolume * 100f, v => S.ClsPreviewVolume = v / 100f, "0", 1f,
                   () => { Tweaks.ApplyClsPreviewVolume(); Apply(); });
            c = Card(p, "Gameplay");
            Toggle(c, "Hide planet orbit rings", () => S.HidePlanetRings, v => S.HidePlanetRings = v);
            Action recolour = () => { PlanetColors.Refresh(); Apply(); };
            var colours = Group(c, "Custom planet colors", Bind(() => S.PlanetColorsEnabled, v => S.PlanetColorsEnabled = v, recolour));
            Action<VisualElement, string, Func<KvColor>, Action<KvColor>> pick = (at, label, get, set) =>
                C.Colour(at, label, Bind(() => get().ToColor(), v => set(new KvColor { R = v.r, G = v.g, B = v.b, A = 1f }), recolour));
            pick(colours, "Fire planet", () => S.PlanetFireColor, v => S.PlanetFireColor = v);
            pick(colours, "Ice planet", () => S.PlanetIceColor, v => S.PlanetIceColor = v);
            var parts = Group(colours, "Separate tail and ring colors", Bind(() => S.PlanetPartColors, v => S.PlanetPartColors = v, recolour));
            pick(parts, "Fire tail", () => S.PlanetFireTailColor, v => S.PlanetFireTailColor = v);
            pick(parts, "Fire ring", () => S.PlanetFireRingColor, v => S.PlanetFireRingColor = v);
            pick(parts, "Ice tail", () => S.PlanetIceTailColor, v => S.PlanetIceTailColor = v);
            pick(parts, "Ice ring", () => S.PlanetIceRingColor, v => S.PlanetIceRingColor = v);

            c = Card(p, "Custom countdown",
                "Restarting from a checkpoint replays the tiles before it\n"
                + "at the level's own tempo, which past ~600 BPM is too fast\n"
                + "to read. This speeds those tiles up by a power of two until\n"
                + "the ticks land in the range below, then pulls the audio back\n"
                + "by the same amount — the song is never re-pitched and the\n"
                + "first real hit still falls on its beat.");
            // Switching it off puts any stretched tiles back at once.
            var on = Group(c, "Slow the countdown", Bind(() => S.CountdownSlowdown, v => S.CountdownSlowdown = v,
                                   () => { Countdown.OnSettingChanged(); Apply(); }));
            Slider(on, "Minimum tempo", 100f, 1000f, () => S.CountdownMinBpm,
                   v => { S.CountdownMinBpm = v; if (S.CountdownMaxBpm < v) S.CountdownMaxBpm = v; }, "0", 10f);
            Slider(on, "Maximum tempo", 100f, 1000f, () => S.CountdownMaxBpm, v => S.CountdownMaxBpm = Mathf.Max(v, S.CountdownMinBpm), "0", 10f);
        }

        private static readonly string[] Channels = { "Stable", "Beta", "Alpha" };   // stored in English

        private static void Misc(VisualElement p)
        {
            Page(p, "Misc");
            var c = Card(p, "Updates");
            C.Info(c, "Installed", () => UpdateChecker.InstalledVersion);
            C.Info(c, "Status", Topaz.UI.Pages.PageMisc.StatusLine);
            C.Choice(c, "Build channel", Bind(() => (int)UpdateChecker.Channel, v => S.UpdateChannel = Channels[v],
                     () => { Apply(); UpdateChecker.CheckNow(); }), o =>   // the answer on screen is another channel's
            {
                o.Items = Channels;
                o.Help = "Alpha and Beta include everything below them. Switching to a lower channel offers the newest build there, even if that is older than what you have.";
            });
            Button(c, "Check for updates", UpdateChecker.CheckNow, "Check now");
            C.Live(c, Topaz.UI.Pages.PageMisc.ActionLabel, box =>
            {
                string act = Topaz.UI.Pages.PageMisc.ActionLabel();
                if (act != null) Button(box, act, UpdateChecker.InstallLatest, "Install");
            });
            Button(c, "Open releases page", () => Application.OpenURL(UpdateChecker.ReleasesPage));

            c = Card(p, "Optimizations");
            SwitchPage(c, "Optimizations", Bind(() => S.OptimizationsEnabled, v => S.OptimizationsEnabled = v), Optimizations);
            C.Info(c, "RAM savings (last scene load)", () => MainClass.LastUnloadSavingsBytes < 0 ? "—"
                : (MainClass.LastUnloadSavingsBytes / (1024f * 1024f)).ToString("+0.00;-0.00;0.00") + " MB");

            c = Card(p, "Debug");
            Button(c, "View log", PrismBridge.ToggleDebug);
            // A real reload from the DLL on disk, unlike Force reload below (a font rescan).
            C.Action(c, "Reload Topaz", "Reload", () =>
            {
                _reloadNote = ModReload.Request(MainClass.Entry);
                if (_reloadNote == null) TopazMenu.Hide();
            }, o => o.Tooltip = "Loads Topaz again from its files, so a new version runs without restarting the game.");
            C.Live(c, () => _reloadNote ?? "", q => { if (!string.IsNullOrEmpty(_reloadNote)) Note(q, _reloadNote); });
            var dev = Group(c, "Debug mode", Bind(() => S.DebugMode, v => S.DebugMode = v));
            Button(dev, "Force reload", MainClass.RequestForceReload, "Reload");
            C.Text(dev, "Filter", Facet.Bind.To(() => GameProbe.Filter, v => { GameProbe.Filter = v ?? ""; if (GameFontApplier.DiagEnabled) TraceFilter(); }));
            Button(dev, "Dump texts", GameProbe.DumpTexts, "Dump");
            Button(dev, "Dump images", GameProbe.DumpImages, "Dump");
            Button(dev, "Dump assets (sprites/textures)", GameProbe.DumpAssets, "Dump");
            C.Text(dev, "Component type", Facet.Bind.To(() => _component, v => _component = v));
            Button(dev, "Dump components", () => GameProbe.DumpComponents(_component), "Dump");
            C.Toggle(dev, "Trace font sweep", Facet.Bind.To(() => GameFontApplier.DiagEnabled, v => { GameFontApplier.DiagEnabled = v; TraceFilter(); }));
        }

        private static string _component = "";
        // Why the last Reload Topaz press didn't reload; null after one that did.
        private static string _reloadNote;

        private static void TraceFilter()
            => GameFontApplier.DiagFilter = string.IsNullOrEmpty(GameProbe.Filter) ? null : new[] { GameProbe.Filter };

        private static void Optimizations(VisualElement b)
        {
            var c = Card(b, null);
            Toggle(c, "Spectrum Throttle (every 2nd frame)", () => S.OptSpectrumThrottle, v => S.OptSpectrumThrottle = v,
                   "Halves AudioSource.GetSpectrumData FFT cost on levels that use audio visualization.");
            if (!GameCompat.CoopEra)   // 3.x frees the CPU copy itself
            {
                Toggle(c, "Texture Non-Readable", () => S.OptTextureNonReadable, v => S.OptTextureNonReadable = v,
                       "Frees CPU-side pixel data after GPU upload. Halves RAM per custom level texture.");
                Toggle(c, "DXT Compression (lossy)", () => S.OptTextureDXT, v => S.OptTextureDXT = v,
                       "Compresses textures to DXT before upload. 4-6x VRAM savings, slight quality loss. Requires Non-Readable.");
            }
            Toggle(c, "Physics NonAlloc", () => S.OptPhysicsNonAlloc, v => S.OptPhysicsNonAlloc = v,
                   "Eliminates per-frame Collider2D[] allocation from decoration hitbox checks.");
            Toggle(c, "Unload Assets on Scene Change", () => S.OptUnloadAssets, v => S.OptUnloadAssets = v,
                   "Forces GC and unloads unused textures/audio between levels to reclaim memory.");
            Toggle(c, "Volume Track DOTween Fix", () => S.OptVolumeTrackDOTween, v => S.OptVolumeTrackDOTween = v,
                   "Prevents abandoned DOTween sequences from being created every frame on Volume-type track colors.");
            Toggle(c, "Skip No-Op Screen Filters", () => S.OptSkipNoOpScreenFilters, v => S.OptSkipNoOpScreenFilters = v,
                   "Skips the screen tile/scroll shader passes when they are set to do nothing.");
            Toggle(c, "Leak Guard", () => S.OptLeakGuard, v => S.OptLeakGuard = v,
                   "Frees textures the game replaces without destroying (decorations, camera, thumbnails, waveforms).");
            Toggle(c, "Fast Bloom", () => S.OptFastBloom, v => S.OptFastBloom = v,
                   "Drops bloom to its cheaper path. Visibly softer glow — off by default.");
            Toggle(c, "Render All Hit Sounds", () => S.OptRenderAllHitSounds, v => { S.OptRenderAllHitSounds = v; if (!v) HitSoundRenderer.StopAll("setting off"); },
                   "Pre-mixes hit sounds on a background thread instead of scheduling one voice each. Experimental — check timing by ear.");
        }

        // ── Settings ─────────────────────────────────────────────────────

        private static void MenuSettings(VisualElement p)
        {
            var shell = TopazMenu.Shell;
            Page(p, "Settings");
            var c = shell.SettingsCard(p, "Menu");
            C.Info(c, "Hotkey", () => "Alt+T");
            if (PrismBridge.Available) shell.PrismLinkRow(c, PrismBridge.ToggleSettings, () => PrismBridge.Available);
        }
    }
}
