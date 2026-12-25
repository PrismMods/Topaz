using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PrismLib.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace Topaz.UI.Menu
{
    /* Topaz's menu on PrismLib's suite shell: the hub Alt+T opens and the window behind it. Only
       PrismBridge's NoInlining doors reach this class, because the shell is newer than some
       PrismLib.UI copies another mod may have loaded first; without it Alt+T opens the uGUI panel. */
    internal static class TopazMenu
    {
        private static SuiteShell _shell;
        private static SuiteHub _hub;

        internal static SuiteShell Shell
        {
            get
            {
                if (_shell != null) return _shell;
                _shell = new SuiteShell(new Adapter());
                _shell.Hidden += MainClass.PersistNow;   // UMM saves only from its own window and on quit
                Dress();
                return _shell;
            }
        }

        internal static void ToggleHub()
        {
            if (_hub == null) _hub = new SuiteHub(Shell);
            Dress();
            _hub.Toggle();
        }

        internal static void Open(string page = null) { Dress(); Shell.Open(Moved(page)); }

        // A page that was folded into another keeps its old key working.
        private static string Moved(string page) => page == "overlay.positions" ? "overlay.display" : page == "settings" ? "appearance" : page;

        internal static void Tick()
        {
            if (_shell != null) _shell.Tick();
            if (_hub != null) _hub.Tick();
        }

        /// A force reload: the language, the fonts or, with a profile, any setting changed. The page is built
        /// again because its gradient editors hold the objects a loaded profile replaced.
        internal static void Relabel()
        {
            if (_shell == null) return;
            _shell.Adapter.Host.RelabelSurfaces();
            Dress();
            _shell.ApplyLook();
            _shell.Nav?.Refresh();
        }

        // Closes whichever is up, before a reload tears both down.
        internal static void Hide()
        {
            if (_hub != null && _hub.Visible) _hub.Hide();
            if (_shell != null && _shell.Visible) _shell.Hide();
        }

        internal static void Dispose()
        {
            if (_hub != null) { _hub.Dispose(); _hub = null; }
            if (_shell != null) { _shell.Dispose(); _shell = null; }
        }

        internal static void Dress()
        {
            if (_shell != null && _shell.Adapter.Host.Theme[Facet.Role.Accent] != Theme.Accent)
                Suite.SetAccent(_shell.Adapter.Host.Theme, Theme.Accent);
        }

        private static Facet.Theme _bars;

        /// The menu's look with the accent sunk into the grey, for the slider bars: a page of them in the full accent glares.
        internal static Facet.Theme Bars()
        {
            if (_bars == null) _bars = Suite.Wear(new Facet.Theme());
            var c = Color.Lerp(_bars[Facet.Role.RowHover], Theme.Accent, 0.4f);
            if (_bars[Facet.Role.Accent] != c) Suite.SetAccent(_bars, c);
            return _bars;
        }

        /// The same notification the uGUI pages raise, so both panels drive one apply path.
        internal static void Apply()
        {
            UICore.OnSettingsChanged?.Invoke();
        }


        // Suite.SansFonts is newer than the shell: without it the menu keeps Facet's own faces.
        private static string[][] Fonts() { try { return SuiteFonts(); } catch { return null; } }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string[][] SuiteFonts() => Suite.SansFonts();

        private sealed class Adapter : SuiteAdapter
        {
            private static Settings S => MainClass.Settings;

            // Made once for the process: Host.Named keeps the first host of a name.
            private static readonly Facet.Host _host = Facet.Host.Create("Topaz", o =>
            {
                o.Log = m => TopazLog.Log("[menu] " + m);
                // The uGUI help popups break their lines by hand; this menu wraps them.
                o.Translate = s => Loc.T(s).Replace('\n', ' ');
                o.Language = () => Loc.Current == SystemLanguage.Korean ? "ko" : "en";
                /* Where a window was dragged lasts the run (Facet keeps it in memory), not past it: each
                   game start opens the menu centred. Here, not in the store: whichever mod wired
                   Window.Read last serves every mod's windows. */
                o.Read = k => Window.Read != null && !Geometry(k) ? Window.Read("topaz." + k) : null;
                o.Write = (k, v) => { if (Window.Write != null && !Geometry(k)) Window.Write("topaz." + k, v); };
                o.SansFonts = Fonts();
                o.LabelIds = true;
            });

            private static bool Geometry(string k) => k.StartsWith("window.", StringComparison.Ordinal);

            private List<SuiteCategory> _categories;
            private Background? _crystal;

            private static Texture2D LoadLogo(string name)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear };
                using (var s = typeof(TopazMenu).Assembly.GetManifestResourceStream(name))
                using (var m = new System.IO.MemoryStream())
                {
                    s.CopyTo(m);
                    t.LoadImage(m.ToArray(), true);
                }
                return t;
            }

            public override Facet.Host Host => _host;
            public override string WindowId => "topaz.settings";
            public override string Title => "Topaz";
            public override Background? HeaderLogo => _crystal ?? (_crystal = Background.FromTexture2D(LoadLogo("Topaz.Crystal.png")));
            public override string Version => "v" + MainClass.Version;
            public override bool SidebarButton => false;
            public override string HomePage => "overlay.stats";
            public override float Scale => Suite.FullSize * Mathf.Clamp(S.UiScale, 0.5f, 2f);
            public override bool BlockInput => S.BlockInputsWhileMenuOpen;
            public override bool KeepEscape => TopazKv.Game.KeyCaptureService.Active;
            public override bool BlockRows => true;
            public override Facet.Theme BarTheme => Bars();
            public override Facet.Bind<bool> Master => Facet.Bind.To(() => S.ModEnabled, MainClass.SetMasterEnabled);
            public override string MasterLabel => "Mod enabled";
            public override bool HubCentred => true;
            public override string HotkeyText => PrismBridge.MenuKey.Shown;
            public override bool CanEditLayout => true;
            public override void OpenLayoutEditor() => LocationEditor.Open();
            public override bool LayoutEditorShowing => GameUiEditor.IsActive;

            public override IList<SuiteCategory> Categories() => _categories ?? (_categories = new List<SuiteCategory>
            {
                Cat("overlay", "Overlay", 0, Icons.Overlay, "overlay.stats", "Stats", "overlay.timing", "Timing",
                    "overlay.level", "Level Info", "overlay.display", "Display"),
                Cat("keyviewer", "Key Viewer", 0, Icons.Keys, "keyviewer", "Key Viewer"),
                Cat("input", "Input", 0, Icons.Input, "input", "Input"),
                Cat("gameui", "Game UI", 0, Icons.Game, "gameui.hide", "Hide UI", "gameui.layout", "Layout"),
                // As in Sapphire: Appearance wears the sliders, and updates have a page of their own.
                Cat("appearance", "Appearance", 1, Icons.Sliders, "appearance", "Appearance"),
                Cat("updates", "Updates", 1, Icons.Updates, "updates", "Updates"),
                Cat("misc", "Misc", 1, Icons.Misc, "misc.tweaks", "Tweaks", "misc.misc", "Performance & Debug"),
            });

            private static SuiteCategory Cat(string key, string label, int group, Texture2D icon, params string[] pages)
            {
                var list = new List<SuitePage>();
                for (int i = 0; i < pages.Length; i += 2) list.Add(new SuitePage { Key = pages[i], Label = pages[i + 1] });
                return new SuiteCategory
                {
                    Key = key, Label = label, Group = group, Tabs = list.Count > 1, Pages = () => list,
                    Icon = Background.FromTexture2D(icon),
                };
            }

            public override void BuildPage(VisualElement panel, SuitePage page) => Pages.Build(panel, page.Key);

            public override IList<SuiteHubButton> HubButtons() => new[]
            {
                new SuiteHubButton { Id = "edit-layout", Label = "Edit Positions", Icon = Background.FromTexture2D(Icons.Move),
                                     Click = LocationEditor.Open, Showing = () => GameUiEditor.IsActive },
            };
        }
    }
}
