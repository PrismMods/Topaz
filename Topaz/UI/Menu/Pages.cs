using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using C = Facet.Controls;

namespace Topaz.UI.Menu
{
    /* The menu's pages. Labels, ranges and what a change runs are the uGUI panel's (UI/Pages): the
       English label is the Loc key, and both panels write the same Settings. */
    internal static partial class Pages
    {
        private static Settings S => MainClass.Settings;
        private static void Apply() => TopazMenu.Apply();

        internal static void Build(VisualElement p, string key)
        {
            switch (key)
            {
                case "overlay.stats": Stats(p); break;
                case "overlay.timing": Timing(p); break;
                case "overlay.level": LevelInfo(p); break;
                case "overlay.display": Display(p); break;
                case "overlay.positions": Positions(p); break;
                case "keyviewer": KeyViewerPage(p); break;
                case "input": InputPage(p); break;
                case "gameui.hide": HideUi(p); break;
                case "gameui.layout": GameLayout(p); break;
                case "appearance": Appearance(p); break;
                case "misc.tweaks": TweaksPage(p); break;
                case "misc.misc": Misc(p); break;
                case "settings": MenuSettings(p); break;
            }
        }

        // ── rows ─────────────────────────────────────────────────────────

        // `then` is what the uGUI row ran after the write; the settings notification unless told otherwise.
        private static Facet.Bind<T> Bind<T>(Func<T> get, Action<T> set, Action then = null)
            => Facet.Bind.To(get, v => { set(v); if (then != null) { then(); } else Apply(); });

        private static Facet.Control<bool> Toggle(VisualElement p, string label, Func<bool> get, Action<bool> set, string help = null, Action then = null)
            => C.Toggle(p, label, Bind(get, set, then), o => o.Tooltip = help);

        private static void SwitchPage(VisualElement p, string label, Facet.Bind<bool> on, Action<VisualElement> build)
            => Left(C.ToggleSubPage(p, label, on, build));

        private static VisualElement Group(VisualElement p, string label, Facet.Bind<bool> on)
        {
            var body = C.ToggleGroup(p, label, on, out var c);
            Left(c);
            return body;
        }

        // As in Celestine, a switch with settings under it (a page, a group) stands before its label;
        // a plain one and a page header's own stay at the row's end.
        private static void Left(Facet.Control<bool> c)
        {
            var s = c.Root.Q("control");
            c.Root.Insert(0, s);
            s.style.marginLeft = 0f;
            s.style.marginRight = 10f;
        }

        private static void Slider(VisualElement p, string label, float min, float max, Func<float> get, Action<float> set,
                                   string format = "0.00", float step = 0f, Action then = null)
            => C.Slider(p, label, Bind(get, set, then), o => { o.Min = min; o.Max = max; o.Format = format; o.Step = step; });

        private static void Whole(VisualElement p, string label, int min, int max, Func<int> get, Action<int> set)
            => C.IntSlider(p, label, Bind(get, set), o => { o.Min = min; o.Max = max; });

        private static void Pick(VisualElement p, string label, string[] items, Func<int> get, Action<int> set, Action then = null)
            => C.Choice(p, label, Bind(get, set, then), o => o.Items = items);

        // `or` is shown while the settings hold no colour; nothing is stored until the player picks one.
        private static void Colour(VisualElement p, string label, Func<KvColor> get, Action<KvColor> set, Color or)
            => C.Colour(p, label, Bind(() => get()?.ToColor() ?? or, c => set(new KvColor { R = c.r, G = c.g, B = c.b, A = c.a })),
                        o => o.Alpha = true);

        private static VisualElement Page(VisualElement p, string title, Facet.Bind<bool> on = null)
        {
            var head = C.PageHeader(p, title, on);
            PrismLib.UI.Toolkit.Suite.AlignHeader(head.Root);
            return p;
        }

        // `help` shows while the pointer rests on the card.
        private static VisualElement Card(VisualElement p, string title, string help = null)
        {
            var card = C.Card(p, title);
            if (help != null) Facet.Words.Tip(card.parent, help);
            return card;
        }

        // A list entry, its name lined up with the text of the rows under it.
        private static VisualElement Item(VisualElement p, string title, string note = null)
        {
            var actions = C.Item(p, title, note);
            var s = Facet.Theme.For(p).Sizes;
            actions.parent.style.paddingLeft = s.Line + s.Pad;
            return actions;
        }

        // Lined up with the text of a card's rows.
        private static void Note(VisualElement p, string text)
        {
            var t = Facet.Ui.Muted(p, text);
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.paddingLeft = t.style.paddingRight = Facet.Theme.For(p).Sizes.Pad;
            t.style.marginTop = t.style.marginBottom = 4f;
        }

        private static void Button(VisualElement p, string label, Action click, string button = "Open") => C.Action(p, label, button, click);

        // ── fonts ────────────────────────────────────────────────────────

        private static IList<FontLoader.FontEntry> Fonts => UICore.AvailableFonts ?? (IList<FontLoader.FontEntry>)new FontLoader.FontEntry[0];

        private static string Family(string font) { FontLoader.SplitWeight(font ?? "", out string f, out _); return f; }
        private static string WeightOf(string font) { FontLoader.SplitWeight(font ?? "", out _, out string w); return w; }

        private static string Shown(string font) => (FontLoader.Find(Fonts, font) ?? Fonts.FirstOrDefault())?.Name;

        private static List<string> Weights(string font) => Fonts.Where(e => Family(e.Name) == Family(Shown(font)))
            .Select(e => WeightOf(e.Name)).Where(w => !string.IsNullOrEmpty(w)).Distinct().OrderBy(FontLoader.WeightRank).ToList();

        // The family's entry in `weight`, else its Regular, else its lightest.
        private static FontLoader.FontEntry Entry(string family, string weight)
        {
            var all = Fonts.Where(e => Family(e.Name) == family).OrderBy(e => FontLoader.WeightRank(WeightOf(e.Name))).ToList();
            return all.FirstOrDefault(e => WeightOf(e.Name) == weight) ?? all.FirstOrDefault(e => WeightOf(e.Name) == "Regular") ?? all.FirstOrDefault();
        }

        /* A family dropdown, and with `weight` its weights under it. `none` adds a first choice that
           picks no font: isNone says it is chosen, set(null) chooses it. Rebuilt when the fonts are
           scanned again. */
        private static void Font(VisualElement p, string label, Func<string> get, Action<FontLoader.FontEntry> set,
                                 bool weight = false, string none = null, Func<bool> isNone = null)
        {
            C.Live(p, () => (object)UICore.AvailableFonts, box =>
            {
                var families = Fonts.Select(e => Family(e.Name)).Distinct().OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
                if (families.Count == 0 && none == null) { C.Info(box, label, () => Loc.T("(none loaded)")); return; }
                if (none != null) families.Insert(0, null);
                C.Dropdown(box, label, Facet.Bind.To(() => isNone != null && (isNone() || Fonts.Count == 0) ? null : Family(Shown(get())),
                    f => { set(f == null ? null : Entry(f, WeightOf(Shown(get())))); Fonted(); }), families, f => f == null ? Loc.T(none) : f);
            });
            if (weight) C.Live(p, () => isNone != null && isNone() ? null : Family(Shown(get())), box =>
            {
                var weights = isNone != null && isNone() ? new List<string>() : Weights(get());
                if (weights.Count < 2) return;
                C.Dropdown(box, "Weight", Facet.Bind.To(() => WeightOf(Shown(get())),
                    w => { set(Entry(Family(Shown(get())), w)); Fonted(); }), weights, w => w);
            });
        }

        /// A part's own weight over its font's: shown while the family has more than one.
        private static void Weight(VisualElement p, string label, Func<string> font, Func<string> get, Action<string> set, bool heaviest = false)
        {
            C.Live(p, () => Family(Shown(font())) + Fonts.Count, box =>
            {
                var weights = Weights(font());
                if (weights.Count < 2) return;
                if (heaviest) weights.Insert(0, FontLoader.WeightHeaviest);
                weights.Insert(0, "");
                C.Dropdown(box, label, Facet.Bind.To(() => weights.FirstOrDefault(w => string.Equals(w, get(), StringComparison.OrdinalIgnoreCase)) ?? "",
                    w => { set(w); Fonted(); }), weights, w => w == "" ? Loc.T("Use Default") : w);
            });
        }

        private static void Fonted() { MainClass.ApplySelectedFont(); Apply(); }

        // ── gradients ────────────────────────────────────────────────────

        private static void Gradient(VisualElement p, ColorGradient g)
        {
            Toggle(p, "Solid", () => g.IsSolid, v => g.IsSolid = v);
            var ramp = C.When(p, () => !g.IsSolid);
            ramp.style.paddingLeft = ramp.style.paddingRight = Facet.Theme.For(p).Sizes.Pad;
            var stops = g.Stops.Select(s => new Facet.GradientStop { Position = s.Progress, Colour = new Color(s.R, s.G, s.B, s.A) }).ToList();
            new Facet.GradientEditor(ramp, null, stops, () =>
            {
                g.Stops.Clear();
                // Evaluate walks the stops in order.
                foreach (var s in stops.OrderBy(s => s.Position))
                    g.Stops.Add(new ColorStop { Progress = s.Position, R = s.Colour.r, G = s.Colour.g, B = s.Colour.b, A = s.Colour.a });
                Apply();
            });
            C.Colour(C.When(p, () => g.IsSolid), "Color", Bind(
                () => g.Stops.Count > 0 ? new Color(g.Stops[0].R, g.Stops[0].G, g.Stops[0].B, g.Stops[0].A) : Color.white,
                c =>
                {
                    if (g.Stops.Count == 0) g.Stops.Add(new ColorStop());
                    var s = g.Stops[0]; s.R = c.r; s.G = c.g; s.B = c.b; s.A = c.a;
                }), o => o.Alpha = true);
            var perfect = Group(p, "Perfect color (t=1)", Bind(() => g.HasPerfectColor, v => g.HasPerfectColor = v));
            C.Colour(perfect, "Color", Bind(() => new Color(g.PR, g.PG, g.PB, g.PA),
                c => { g.PR = c.r; g.PG = c.g; g.PB = c.b; g.PA = c.a; }), o => o.Alpha = true);
        }
    }
}
