using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Topaz.UI.Pages;
using UnityEngine;
using UnityEngine.UIElements;
using C = Facet.Controls;
using Capture = TopazKv.Game.KeyCaptureService;

namespace Topaz.UI.Menu
{
    internal static partial class Pages
    {
        // ── Key Viewer ───────────────────────────────────────────────────

        private static void KeyViewerPage(VisualElement p)
        {
            Page(p, "Key Viewer", Bind(() => S.ShowKeyViewer, v => S.ShowKeyViewer = v, KvRebuild));
            KvSide(Card(p, null), false, () => S.ShowHandViewer, v => S.ShowHandViewer = v);
            KvSide(Card(p, null), true, () => S.ShowFootViewer, v => S.ShowFootViewer = v);

            var c = Card(p, "Display");
            Toggle(c, "Hide in level editor", () => S.HideKeyViewerInEditor, v => S.HideKeyViewerInEditor = v);
            Toggle(c, "Hide in main menu", () => S.HideKeyViewerInMainMenu, v => S.HideKeyViewerInMainMenu = v);
            Font(c, "Font", () => S.KeyViewerFontName, e => S.KeyViewerFontName = e.Name);
            Weight(c, "Label weight", () => S.EffectiveKeyViewerFont, () => S.KeyViewerLabelWeight, v => S.KeyViewerLabelWeight = v);
            Weight(c, "Count weight", () => S.EffectiveKeyViewerFont, () => S.KeyViewerCountWeight, v => S.KeyViewerCountWeight = v);

            C.SubPage(Card(p, null), "DM Note presets", DmNotePage);
        }

        private static void KvRebuild() { Apply(); UICore.OnKeyViewerRebuild?.Invoke(); }

        private static List<KeyViewerPreset> KvPresets(bool foot)
            => foot ? S.KvFootPresets ?? (S.KvFootPresets = new List<KeyViewerPreset>()) : S.KvHandPresets ?? (S.KvHandPresets = new List<KeyViewerPreset>());

        private static void KvUse(bool foot, int i) { if (foot) S.KvActiveFoot = i; else S.KvActiveHand = i; }

        private static void KvAdd(bool foot, KeyViewerPreset k)
        {
            k.EnsureDefaults();
            KvPresets(foot).Add(k);
            KvUse(foot, KvPresets(foot).Count - 1);
            KvRebuild();
        }

        // The side's switch carries its name and leads its rows, which are dimmed and dead while it is off.
        private static void KvSide(VisualElement c, bool foot, Func<bool> on, Action<bool> setOn)
        {
            c = Group(c, foot ? "Key Viewer (Foot)" : "Key Viewer (Hand)", Bind(on, setOn, KvRebuild),
                      foot ? "A second set of keys, for pedals or other keys you press with your feet."
                           : "The keys you press with your hands.");
            C.Live(c, () => string.Join("\n", KvPresets(foot).Select(x => x.Name)), box =>
                C.Dropdown(box, "Preset", Bind(() => foot ? S.KvActiveFoot : S.KvActiveHand, v => KvUse(foot, v), KvRebuild), o =>
                {
                    o.Items = KvPresets(foot).Select(x => x.Name).ToList();
                    o.Tooltip = "The saved set of keys, layout and colors that is shown.";
                }));
            C.SubPage(c, foot ? "Edit foot preset" : "Edit hand preset", b => PresetPage(b, foot));
            // A new preset becomes the one in use, so the arrow above opens it.
            Button(c, foot ? "Add foot preset" : "Add hand preset",
                   () => KvAdd(foot, new KeyViewerPreset { Name = (foot ? "Foot " : "Hand ") + (KvPresets(foot).Count + 1) }), "Add");
        }

        private static string _dmStatus;

        private static void DmNotePage(VisualElement b)
        {
            _dmStatus = null;
            int scan = 0;
            Note(b, "Drop a DM Note preset.json into the DmNote folder,\n"
                  + "then import it as a hand or foot preset.\n"
                  + "Export (in a preset's editor) writes a preset.json\n"
                  + "DM Note can open. Layout, binds, and colors carry\n"
                  + "over; rain and ghost keys as far as DM Note allows.");
            var c = Card(b, null);
            C.Live(c, () => scan + _dmStatus, box =>
            {
                var names = DmNotePreset.ListFiles();
                if (names.Count == 0) Note(box, "No .json files in the DmNote folder yet.");
                foreach (var name in names)
                {
                    string n = name;
                    var row = Item(box, n);
                    Facet.Ui.Btn(row, "To hand", () => DmImport(n, false));
                    Facet.Ui.Btn(row, "To foot", () => DmImport(n, true));
                }
                if (_dmStatus != null) Note(box, _dmStatus);
            });
            Button(c, "Rescan folder", () => scan++, "Rescan");
            Button(c, "DM Note folder", () => OsShell.OpenFolder(DmNotePreset.DirPath()), "Open folder");
        }

        private static void DmImport(string name, bool foot)
        {
            if (DmNotePreset.Import(name, out var k, out string error)) { KvAdd(foot, k); _dmStatus = Loc.T("Imported and in use: ") + k.Name; }
            else { TopazLog.Log("DmNote: " + error); _dmStatus = Loc.T("Failed: ") + error; }
        }

        // ── One preset ───────────────────────────────────────────────────

        private static bool _rebinding;             // a click on a key in the strip rebinds it instead of opening its page
        private static KeyViewerCell _armed;        // the strip's key waiting for a press
        private static int _ghost = -1;             // the ghost slot waiting for a press
        private static string _exported;

        private static void PresetPage(VisualElement b, bool foot)
        {
            var k = foot ? S.Foot : S.Hand;
            if (k == null) { Note(b, "No preset is in use."); return; }
            k.EnsureDefaults();
            if (k.Rows == null) k.Rows = new List<KeyViewerRow>();
            var nav = Facet.Nav.Active;
            _exported = null;
            _rebinding = false;

            C.Text(Card(b, null), "Name", Bind(() => k.Name ?? "", v => k.Name = v));

            var c = Card(b, "Keys");
            Note(c,
                "Click a key for its settings, right-click to rebind or\n"
                + "delete it, drag it to move it along its row.\n"
                + "With Rebind mode on, a click waits for the new key.\n"
                + "A row's arrow opens its height and rain.");
            C.Toggle(c, "Rebind mode", Facet.Bind.To(() => _rebinding, v => { _rebinding = v; Disarm(); }), o =>
            {
                o.Undoable = false;
                o.Tooltip = "While on, a click on a key below waits for the new key to press instead of opening its settings.";
            });
            C.Live(c, () => k.Rows.Count, box =>
            {
                for (int i = 0; i < k.Rows.Count; i++)
                {
                    var row = k.Rows[i];
                    C.SubPage(box, Loc.T("Row") + " " + (i + 1), r => RowPage(r, k, row));
                    KeyStrip(box, nav, k, row, i);
                }
            });
            Button(c, "Add row", () => { k.Rows.Add(new KeyViewerRow()); KvRebuild(); }, "Add");
            Facet.Ui.WhileAttached(c, () => { }, Disarm);

            c = Card(b, "Size and position");
            Slider(c, "Key width", 20f, 200f, () => k.KeyWidth, v => k.KeyWidth = v, "0", 1f, KvRebuild, "How wide a normal key is.");
            Slider(c, "Gap", 0f, 30f, () => k.Gap, v => k.Gap = v, "0", 1f, KvRebuild, "The space between one key and the next.");
            Percent(c, "Horizontal position", () => k.X, v => k.X = v, AcrossHelp);
            Percent(c, "Vertical position", () => k.Y, v => k.Y = v, UpHelp);
            Slider(c, "Scale", 0.25f, 3f, () => k.Scale, v => k.Scale = v);

            c = Card(b, "Style");
            SwitchPage(c, "Background", Bind(() => k.ShowBackground, v => k.ShowBackground = v, KvRebuild), s =>
                TwoColours(Card(s, null), () => k.BgIdle, v => k.BgIdle = v, () => k.BgHeld, v => k.BgHeld = v),
                "A filled box behind each key.");
            SwitchPage(c, "Border", Bind(() => k.ShowBorder, v => k.ShowBorder = v, KvRebuild), s =>
            {
                var d = Card(s, null);
                Slider(d, "Radius", 0f, 64f, () => k.Radius, v => k.Radius = Mathf.RoundToInt(v), "0", 1f, KvRebuild, "How round the corners of a key are.");
                Slider(d, "Width", 0f, 16f, () => k.BorderWidth, v => k.BorderWidth = v, "0.0", 0.5f, KvRebuild, "How thick the outline is.");
                TwoColours(d, () => k.BorderIdle, v => k.BorderIdle = v, () => k.BorderHeld, v => k.BorderHeld = v);
            }, "An outline around each key.");
            SwitchPage(c, "Label Text", Bind(() => k.ShowLabel, v => k.ShowLabel = v, KvRebuild), s =>
            {
                var d = Card(s, null);
                Whole(d, "Font size", 6, 48, () => k.LabelSize, v => k.LabelSize = v);
                TwoColours(d, () => k.TxtIdle, v => k.TxtIdle = v, () => k.TxtHeld, v => k.TxtHeld = v);
            }, "The key's name written on it.");
            SwitchPage(c, "Count Text", Bind(() => k.ShowCount, v => k.ShowCount = v, KvRebuild), s =>
            {
                var d = Card(s, null);
                Whole(d, "Font size", 6, 48, () => k.CountSize, v => k.CountSize = v);
                TwoColours(d, () => k.CountIdle, v => k.CountIdle = v, () => k.CountHeld, v => k.CountHeld = v);
            }, "How many times each key has been pressed, written on it.");
            SwitchPage(c, "Key Rain", Bind(() => k.ShowRain, v => k.ShowRain = v, KvRebuild), s => RainPage(s, k),
                       "Bars that rise from a key for as long as you hold it.");
            if (!foot) SwitchPage(c, "Ghost Keys", Bind(() => k.GhostKeysEnabled, v => k.GhostKeysEnabled = v, KvRebuild), s => GhostPage(s, k),
                                  "Extra keys that make rain on the top row without counting as a press.");

            c = Card(b, "Preset");
            Toggle(c, "Persist counts", () => k.PersistCounts, v => k.PersistCounts = v,
                   "Keeps the press counts when you close the game instead of starting from zero each time.");
            Button(c, "Export to DM Note", () => _exported = DmNotePreset.Export(k, out string path, out string error)
                ? Loc.T("Exported to DmNote/") + Path.GetFileName(path) : Loc.T("Failed: ") + error, "Export");
            C.Live(c, () => _exported, box => { if (_exported != null) Note(box, _exported); });
            C.DangerButton(c, "Reset counters", () => { if (KeyViewer.Instance != null) { KeyViewer.Instance.ResetCounts(); Apply(); } });
            C.DangerButton(C.When(c, () => KvPresets(foot).Count > 1), "Delete this preset", () =>
            {
                var all = KvPresets(foot);
                if (all.Count < 2 || !all.Remove(k)) return;
                KvUse(foot, Mathf.Clamp(foot ? S.KvActiveFoot : S.KvActiveHand, 0, all.Count - 1));
                KvRebuild();
                nav?.Pop();
            });
        }

        private static void TwoColours(VisualElement c, Func<KvColor> idle, Action<KvColor> setIdle, Func<KvColor> held, Action<KvColor> setHeld)
        {
            Colour(c, "Released", idle, setIdle, Color.white, "The color while the key is not held.");
            Colour(c, "Pressed", held, setHeld, Color.white, "The color while the key is held down.");
        }

        private static void RainPage(VisualElement b, KeyViewerPreset k)
        {
            var c = Card(b, "Track");
            Slider(c, "Track length", 50f, 1000f, () => k.RainTrackLength, v => k.RainTrackLength = v, "0", 1f,
                   help: "How far the rain travels from its key before it is gone.");
            Slider(c, "Fade start", 0f, 1000f, () => k.RainDistance, v => k.RainDistance = v, "0", 1f,
                   help: "How far along the track the rain starts to fade out.");
            Slider(c, "Speed", 50f, 2000f, () => k.RainSpeed, v => k.RainSpeed = v, "0' px/s'", 10f, help: "How fast the rain moves.");
            c = Card(b, "Shape");
            Slider(c, "Width step", 0f, 30f, () => k.RainWidthStep, v => k.RainWidthStep = v, "0.0", 0.5f,
                   help: "How much narrower the rain gets for each row below the top one.");
            Whole(c, "Corner radius", 0, 20, () => k.RainRadius, v => k.RainRadius = v);
            c = Card(b, "Shadow");
            Slider(c, "Size", 0f, 40f, () => k.RainShadowSize, v => k.RainShadowSize = v, "0.0", 0.5f);
            Colour(c, "Color", () => k.RainShadowColor, v => k.RainShadowColor = v, new Color(0f, 0f, 0f, 0.05f));
            c = Card(b, "Glow", "The tint multiplies the rain color, so white glows\nin each key's own color.");
            Slider(c, "Size", 0f, 60f, () => k.RainGlowSize, v => k.RainGlowSize = v, "0.0", 0.5f);
            Colour(c, "Tint", () => k.RainGlowColor, v => k.RainGlowColor = v, new Color(1f, 1f, 1f, 0.5f));
        }

        // ── Its rows and keys ────────────────────────────────────────────

        private static void RowPage(VisualElement b, KeyViewerPreset k, KeyViewerRow row)
        {
            var nav = Facet.Nav.Active;
            var c = Card(b, null);
            Slider(c, "Height", 30f, 200f, () => row.Height, v => row.Height = v, "0", 1f, KvRebuild);
            var rain = Group(c, "Show rain", Bind(() => row.ShowRain, v => row.ShowRain = v, KvRebuild), "The keys of this row make rain.");
            // 0 follows the preset's Width step, which cannot narrow the top row.
            Slider(rain, "Rain width (0 = auto)", 0f, 200f, () => row.RainWidth, v => row.RainWidth = v, "0", 1f, KvRebuild,
                   "How wide this row's rain is; 0 follows the preset's Width step.");
            // RainColorCustom keeps "accent as theme" off a color chosen here.
            Colour(rain, "Rain color", () => row.RainColor, v => { row.RainColor = v; row.RainColorCustom = true; }, Color.white);
            if (k.Rows.Count > 1)
                C.DangerButton(Card(b, null), "Delete this row", () => { k.Rows.Remove(row); KvRebuild(); nav?.Pop(); });
        }

        private static bool IsStat(KeyViewerCell c) => c.Token == "KPS" || c.Token == "Total";

        private static string CellText(KeyViewerCell c)
        {
            if (c == _armed) return "…";
            string t = !string.IsNullOrEmpty(c.Label) ? c.Label : KeyTokens.PrettyTokenLabel(c.Token);
            return string.IsNullOrEmpty(t) ? "?" : t;
        }

        private static void KeyStrip(VisualElement p, Facet.Nav nav, KeyViewerPreset k, KeyViewerRow row, int index)
        {
            var strip = C.Reorder<KeyViewerCell>(p, o =>
            {
                o.Id = "kv-row-" + index;
                o.Items = () => row.Cells;
                o.Text = CellText;
                // A key that names its own page reads as a key, not as a tab.
                o.Build = (face, c) =>
                {
                    Facet.Ui.SetBorderWidth(face, 1f);
                    var line = new Color(1f, 1f, 1f, 0.16f);
                    face.style.borderTopColor = face.style.borderBottomColor = face.style.borderLeftColor = face.style.borderRightColor = line;
                };
                o.Selected = c => c == _armed;
                o.Select = c => { if (_rebinding) Arm(k, c); else nav?.Push("Key", b => CellPage(b, k, c)); };
                o.Move = (from, to) => { var c = row.Cells[from]; row.Cells.RemoveAt(from); row.Cells.Insert(to, c); KvRebuild(); };
                o.Menu = c => new List<Facet.MenuItem>
                {
                    new Facet.MenuItem { Text = "Change key", Run = () => Arm(k, c), Enabled = () => !IsStat(c) },
                    new Facet.MenuItem { Text = "Delete this key", Run = () => { if (_armed == c) Disarm(); row.Cells.Remove(c); KvRebuild(); } },
                };
                o.Add = () => new List<Facet.MenuItem>
                {
                    new Facet.MenuItem { Text = "Key", Run = () => { var c = new KeyViewerCell(); row.Cells.Add(c); Arm(k, c); } },
                    new Facet.MenuItem { TextOf = () => "KPS", Run = () => AddStat(row, "KPS") },
                    new Facet.MenuItem { TextOf = () => "Total", Run = () => AddStat(row, "Total") },
                };
            });
            strip.Root.style.marginLeft = strip.Root.style.marginRight = Facet.Theme.For(p).Sizes.Pad;
            strip.Root.style.marginBottom = 6f;
            // Sized to its keys, the strip can come out a hair narrower than they are and wrap the last one: it wraps only once they outgrow the page.
            var keys = strip.Root.Query<VisualElement>().Where(e => e.style.flexWrap.value == Wrap.Wrap).First();
            // The + is taller than the keys it follows: up by half the difference, it stands level with them.
            // Facet's is a bare glyph: here a button like any other, which says what it adds.
            var plus = strip.Root.Query<Button>().Where(x => x.text == "＋").First();
            if (plus != null)
            {
                plus.style.marginTop = -Facet.Theme.For(p).Sizes.Gap / 2f;
                Facet.Words.Label(plus, "＋ Add key");
                Facet.Paint.Look(plus, Facet.Theme.For(plus).Looks.Button);
                Facet.Words.Tip(plus, "Adds a key, or a KPS or Total counter, to the end of this row.");
            }
            if (keys != null) Facet.Events.On<GeometryChangedEvent>(keys, e =>
            {
                float w = plus != null ? plus.layout.width : float.NaN;
                float need = float.IsNaN(w) || w <= 0f ? 48f : w + 8f;   // the + after them
                foreach (var key in keys.Children()) need += key.layout.width + key.resolvedStyle.marginLeft + key.resolvedStyle.marginRight;
                keys.style.flexWrap = need < strip.Root.contentRect.width ? Wrap.NoWrap : Wrap.Wrap;
            });
        }

        private static void AddStat(KeyViewerRow row, string token) { row.Cells.Add(new KeyViewerCell { Token = token }); KvRebuild(); }

        private static void Arm(KeyViewerPreset k, KeyViewerCell c)
        {
            if (IsStat(c)) return;
            _armed = c;
            Capture.Start(kc =>
            {
                // The left button picks the next key to rebind; a key's own page binds it.
                if (kc == KeyCode.Mouse0) { Arm(k, c); return; }
                _armed = null;
                Rebind(k, c, KeyTokens.TokenFromKeyCode(kc));
            }, () => { _armed = null; PrismLib.UI.Toolkit.Ui.ConsumeEscape(); });   // the window stays open
        }

        private static void Disarm()
        {
            if (_armed == null) return;
            _armed = null;
            Capture.Cancel();
        }

        private static void Rebind(KeyViewerPreset k, KeyViewerCell c, string token)
        {
            // The token first: TransferKeyCount looks for other keys still on the old one.
            bool had = KeyViewer.TryParseKey(c.Token, out KeyCode old);
            c.Token = token;
            c.Label = null;   // its text named the old key
            if (had && KeyViewer.TryParseKey(token, out KeyCode now)) KeyViewer.Instance?.TransferKeyCount(k, old, now);
            KvRebuild();
        }

        private static void CellPage(VisualElement b, KeyViewerPreset k, KeyViewerCell cell)
        {
            var nav = Facet.Nav.Active;
            var c = Card(b, null);
            if (!IsStat(cell))
                C.Key(c, "Bound key", Facet.Bind.To(() => cell.Token ?? "", v =>
                {
                    Capture.Cancel();
                    // Facet's own prompt names the left button; everything else arrives as a token.
                    Rebind(k, cell, v == "Mouse0" ? KeyTokens.TokenFromKeyCode(KeyCode.Mouse0) : v);
                }), o => { o.Prompt = o.Mouse = true; o.Capture = CaptureInto; o.CancelCapture = Capture.Cancel; });
            C.Text(c, "Display text", Bind(() => cell.Label ?? "", v => cell.Label = string.IsNullOrEmpty(v) ? null : v, KvRebuild),
                   o => o.Tooltip = "What is written on the key. Leave it empty to show the key's own name.");
            Slider(c, "Width", 0.25f, 4f, () => cell.WidthMul, v => cell.WidthMul = v, then: KvRebuild,
                   help: "How wide this key is next to a normal key: 2 is twice as wide.");
            // 0 follows the preset's label size.
            Slider(c, "Font size (0 = preset)", 0f, 48f, () => cell.LabelSize, v => cell.LabelSize = Mathf.RoundToInt(v), "0", 1f, KvRebuild,
                   "The size of this key's text; 0 uses the preset's label font size.");
            if (k.Rows.Count > 1)
                C.Dropdown(c, "Row", Facet.Bind.To(() => k.Rows.FindIndex(r => r.Cells.Contains(cell)), v =>
                {
                    foreach (var r in k.Rows) r.Cells.Remove(cell);
                    k.Rows[v].Cells.Add(cell);
                    KvRebuild();
                }), o => o.Items = k.Rows.Select((r, i) => (i + 1).ToString()).ToList());
            C.DangerButton(Card(b, null), "Delete this key", () => { foreach (var r in k.Rows) r.Cells.Remove(cell); KvRebuild(); nav?.Pop(); });
        }

        private static void CaptureInto(Action<string> got)
            => Capture.Start(kc =>
            {
                // The prompt itself tells a click on Cancel from a click to bind.
                if (kc == KeyCode.Mouse0) CaptureInto(got); else got(KeyTokens.TokenFromKeyCode(kc));
            }, () => got(Facet.Input.ChordCancel));

        // ── Ghost keys ───────────────────────────────────────────────────

        /* One button for each key of the top row: a click on an empty one waits for a key, a click on a set one clears it. */
        private static void GhostPage(VisualElement b, KeyViewerPreset k)
        {
            var c = Card(b, "Slots",
                "Ghost keys spawn rain at the matching top-row position\n"
                + "but don't count as input.\n"
                + "Withholding them from the game needs the key limiter\n"
                + "on (Input tab) — with it off, they still spawn rain\n"
                + "but also hit tiles.");
            if (k.GhostKeys == null) k.GhostKeys = new List<string>();
            int slots = k.Rows.Count == 0 ? 0 : k.Rows[0].Cells.Count(x => !IsStat(x));
            while (k.GhostKeys.Count < slots) k.GhostKeys.Add("None");
            if (k.GhostKeys.Count > slots) k.GhostKeys.RemoveRange(slots, k.GhostKeys.Count - slots);
            if (slots == 0) Note(c, "(top row has no key cells)");
            C.Live(c, () => string.Join(" ", k.GhostKeys) + _ghost, box =>
            {
                var row = Facet.Ui.Row(box);
                row.style.flexWrap = Wrap.Wrap;
                row.style.paddingTop = row.style.paddingBottom = 4f;
                row.style.paddingLeft = row.style.paddingRight = Facet.Theme.For(c).Sizes.Pad;
                for (int i = 0; i < k.GhostKeys.Count; i++)
                {
                    int at = i;
                    string t = k.GhostKeys[i];
                    bool set = !string.IsNullOrEmpty(t) && t != "None";
                    Facet.Ui.Btn(row, _ghost == i ? "…" : set ? "× " + KeyTokens.PrettyTokenLabel(t) : Loc.T("None"), () =>
                    {
                        if (set) { StopGhost(); k.GhostKeys[at] = "None"; KvRebuild(); }
                        else if (_ghost == at) StopGhost();
                        else ArmGhost(k, at);
                    }, own: true);
                }
            });
            Facet.Ui.WhileAttached(c, () => { }, StopGhost);

            // Kept while the switch is off, so the color picked comes back with it.
            var kept = k.GhostRainColor ?? new KvColor { R = 1f, G = 0.9f, B = 0f, A = 1f };
            var on = Group(Card(b, "Color"), "Custom rain color", Bind(() => k.GhostRainColor != null, v => k.GhostRainColor = v ? kept : null, KvRebuild),
                           "Gives the ghost keys' rain a color of its own instead of the row's.");
            Colour(on, "Rain color", () => k.GhostRainColor ?? kept, v => { kept = v; if (k.GhostRainColor != null) k.GhostRainColor = v; }, Color.yellow);
        }

        private static void ArmGhost(KeyViewerPreset k, int slot)
        {
            _ghost = slot;
            Capture.Start(kc =>
            {
                if (kc == KeyCode.Mouse0) { ArmGhost(k, slot); return; }
                _ghost = -1;
                if (slot < k.GhostKeys.Count) k.GhostKeys[slot] = KeyTokens.TokenFromKeyCode(kc);
                KvRebuild();
            }, () => { _ghost = -1; PrismLib.UI.Toolkit.Ui.ConsumeEscape(); });
        }

        private static void StopGhost()
        {
            if (_ghost < 0) return;
            _ghost = -1;
            Capture.Cancel();
        }
    }
}
