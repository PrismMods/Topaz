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
        // ── Key Viewer ───────────────────────────────────────────────────

        // Keys, rows and presets are still edited in the uGUI panel: the shared key viewer editor takes their place later.
        private static void KeyViewerPage(VisualElement p)
        {
            Page(p, "Key Viewer", "The keys you press, drawn over the game.", Bind(() => S.ShowKeyViewer, v => S.ShowKeyViewer = v, KvRebuild));
            KvSide(Card(p, "Hand"), () => S.ShowHandViewer, v => S.ShowHandViewer = v, () => S.KvHandPresets, () => S.KvActiveHand, v => S.KvActiveHand = v);
            KvSide(Card(p, "Foot"), () => S.ShowFootViewer, v => S.ShowFootViewer = v, () => S.KvFootPresets, () => S.KvActiveFoot, v => S.KvActiveFoot = v);

            var c = Card(p, "Display");
            Toggle(c, "Hide in level editor", () => S.HideKeyViewerInEditor, v => S.HideKeyViewerInEditor = v);
            Toggle(c, "Hide in main menu", () => S.HideKeyViewerInMainMenu, v => S.HideKeyViewerInMainMenu = v);
            Font(c, "Font", () => S.KeyViewerFontName, e => S.KeyViewerFontName = e.Name);
            Weight(c, "Label weight", () => S.EffectiveKeyViewerFont, () => S.KeyViewerLabelWeight, v => S.KeyViewerLabelWeight = v);
            Weight(c, "Count weight", () => S.EffectiveKeyViewerFont, () => S.KeyViewerCountWeight, v => S.KeyViewerCountWeight = v);

            Button(Card(p, null), "Edit keys and presets in the classic menu", TopazMenu.OpenClassic);
        }

        private static void KvRebuild() { Apply(); UICore.OnKeyViewerRebuild?.Invoke(); }

        private static void KvSide(VisualElement c, Func<bool> on, Action<bool> setOn, Func<List<KeyViewerPreset>> presets, Func<int> active, Action<int> setActive)
        {
            Toggle(c, "Enabled", on, setOn, then: KvRebuild);
            C.Live(c, () => string.Join("\n", presets().Select(x => x.Name)), box =>
                C.Dropdown(box, "Preset", Bind(active, setActive, KvRebuild), o => o.Items = presets().Select(x => x.Name).ToList()));
        }

        // ── Input ────────────────────────────────────────────────────────

        private static void InputPage(VisualElement p)
        {
            Page(p, "Input");
            var c = Card(p, "Menu");
            Toggle(c, "Block game inputs while menu is open", () => S.BlockInputsWhileMenuOpen, v => S.BlockInputsWhileMenuOpen = v,
                   then: () => { Apply(); TopazMenu.Shell.ApplyLook(); });

            c = Card(p, "Key Limiter");
            Toggle(c, "Enable", () => S.KeyLimiterEnabled, v => S.KeyLimiterEnabled = v);
            Toggle(c, "Use Key Viewer keys (active preset)", () => S.KeyLimiterUseKvKeys, v => S.KeyLimiterUseKvKeys = v);
            LimiterKeys(C.When(c, () => !S.KeyLimiterUseKvKeys));

            c = Card(p, "Chatter Blocker");
            Toggle(c, "Enable", () => S.ChatterBlockerEnabled, v => S.ChatterBlockerEnabled = v);
            Whole(c, "Threshold (ms)", 1, 200, () => S.ChatterThresholdMs, v => S.ChatterThresholdMs = v);
        }

        private static bool _listening, _overStop;

        /* The allowed keys as buttons: a click takes one away. While listening, every key pressed is
           added, or taken away when it is already there; Escape or Stop ends it. */
        private static void LimiterKeys(VisualElement p)
        {
            C.Live(p, () => S.KeyLimiterCustomKeys + _listening, box =>
            {
                var row = Facet.Ui.Row(box);
                row.style.flexWrap = Wrap.Wrap;
                row.style.paddingTop = row.style.paddingBottom = 4f;
                row.style.paddingLeft = row.style.paddingRight = Facet.Theme.For(p).Sizes.Pad;
                var listen = Facet.Ui.Btn(row, _listening ? "■ Stop" : "● Listen", () => { if (_listening) StopListening(); else Listen(); });
                _overStop = false;
                listen.RegisterCallback<PointerEnterEvent>(_ => _overStop = true);
                listen.RegisterCallback<PointerLeaveEvent>(_ => _overStop = false);
                foreach (var t in KeyLimiter.SplitKeyTokens(S.KeyLimiterCustomKeys))
                {
                    string token = t;
                    Facet.Ui.Btn(row, "× " + Topaz.UI.Pages.KeyTokens.PrettyTokenLabel(token), () => Flip(token), own: true);
                }
            });
            Facet.Ui.WhileAttached(p, () => { }, StopListening);
        }

        private static void Listen()
        {
            _listening = true;
            TopazKv.Game.KeyCaptureService.Start(k =>
            {
                // The click that presses Stop is not a key to bind.
                if (k != KeyCode.Mouse0 || !_overStop) Flip(Topaz.UI.Pages.KeyTokens.TokenFromKeyCode(k));
                if (_listening) Listen();
            }, () => { _listening = false; PrismLib.UI.Toolkit.Ui.ConsumeEscape(); });   // the window stays open
        }

        private static void StopListening()
        {
            if (!_listening) return;
            _listening = false;
            TopazKv.Game.KeyCaptureService.Cancel();
        }

        private static void Flip(string token)
        {
            var keys = KeyLimiter.SplitKeyTokens(S.KeyLimiterCustomKeys);
            if (!keys.Remove(token)) keys.Add(token);
            S.KeyLimiterCustomKeys = string.Join(" ", keys.ToArray());
            Apply();
        }

        // ── Game UI › Hide UI ────────────────────────────────────────────

        private static void HideUi(VisualElement p)
        {
            Page(p, "Hide UI", "What you switch on here is hidden from the game's own HUD.", Bind(() => S.HideUiEnabled, v => S.HideUiEnabled = v));
            Toggle(Card(p, null), "Hide all UI", () => S.HideAllUI, v => S.HideAllUI = v);

            // Hiding everything leaves nothing to choose below it.
            var some = C.When(p, () => !S.HideAllUI);
            var c = Card(some, "Individual");
            Toggle(c, "Hit error meter", () => S.HideHitmeter, v => S.HideHitmeter = v);
            Toggle(c, "Autoplay text", () => S.HideAutoplayText, v => S.HideAutoplayText = v);
            Toggle(c, "Autoplay icon", () => S.HideAutoplayIcon, v => S.HideAutoplayIcon = v);
            Toggle(c, "No-Fail", () => S.HideNoFail, v => S.HideNoFail = v);
            Toggle(c, "Difficulty", () => S.HideDifficulty, v => S.HideDifficulty = v);
            Toggle(c, "Song title", () => S.HideLevelName, v => S.HideLevelName = v);
            Toggle(c, "Beta build text", () => S.HideBetaBuild, v => S.HideBetaBuild = v);
            Toggle(c, "Autoplay controls", () => S.HideControlsTip, v => S.HideControlsTip = v);

            var on = C.ToggleGroup(Card(some, "Judgements"), "Hide judgements", Bind(() => S.HideJudgementsEnabled, v => S.HideJudgementsEnabled = v));
            Toggle(on, "All judgements", () => S.HideJudgementsAll, v => S.HideJudgementsAll = v);
            var each = C.When(on, () => !S.HideJudgementsAll);
            Toggle(each, "Perfects", () => S.HideJudgementsPerfect, v => S.HideJudgementsPerfect = v);
            if (Margins.SplitPerfect)
                Toggle(each, "XPerfects", () => S.HideJudgementsXPerfect, v => S.HideJudgementsXPerfect = v);
            Toggle(each, "E/LPerfects", () => S.HideJudgementsELPerfect, v => S.HideJudgementsELPerfect = v);
            Toggle(each, "Early/Late", () => S.HideJudgementsEarlyLate, v => S.HideJudgementsEarlyLate = v);
            Toggle(each, "Misses", () => S.HideJudgementsMiss, v => S.HideJudgementsMiss = v);
            Toggle(each, "Deaths", () => S.HideJudgementsDeath, v => S.HideJudgementsDeath = v);
        }

        // ── Game UI › Layout ─────────────────────────────────────────────

        private static readonly (string Key, string Label, bool Text)[] Elements =
        {
            ("percent", "Death %", true), ("congrats", "Congrats", true), ("strictclear", "Strict Clear", true), ("results", "Results", true),
            ("presstostart", "Press To Start", true), ("countdown", "Countdown", true), ("difficulty", "Difficulty", false),
            ("modifiers", "Modifiers", false), ("autoplay", "Autoplay Text", true),
        };

        private static void GameLayout(VisualElement p)
        {
            Page(p, "Layout", "Where the game's own HUD sits, its size and its font.");
            var c = Card(p, null);
            Button(c, "Edit UI on screen", () => TopazMenu.Shell.EditLayout(GameUiEditor.Open, () => GameUiEditor.IsActive));
            C.DangerButton(c, "Reset layout to Topaz defaults", () => { GameUiLayout.ResetAllToDefaults(); Apply(); });
            C.DangerButton(c, "Reset layout to game defaults", () => { GameUiLayout.ResetAllToGame(); Apply(); });

            c = Card(p, "Game text");
            Font(c, "Game font", () => S.GameFontName, e =>
            {
                S.GameTextUseOverlayFont = e != null;
                if (e != null) S.GameFontName = e.Name; else GameFontApplier.Reapply();   // puts the game's own fonts back
            }, weight: true, none: "Game default", isNone: () => !S.GameTextUseOverlayFont);
            var own = C.When(c, () => S.GameTextUseOverlayFont);
            C.Live(own, () => Family(Shown(S.GameFontName)), box =>
            {
                var weights = Weights(S.GameFontName);
                weights.Insert(0, FontLoader.WeightHeaviest);
                C.Dropdown(box, "Title weight", Facet.Bind.To(
                    () => weights.FirstOrDefault(w => string.Equals(w, S.GameTextTitleWeight, StringComparison.OrdinalIgnoreCase)) ?? weights[0],
                    w => { S.GameTextTitleWeight = w; Fonted(); }), weights, w => w);
            });
            Slider(own, "Game text size", 0.4f, 1.5f, () => S.GameTextScale, v => S.GameTextScale = v, then: GameFontApplier.RequestResize);
            Slider(own, "Line spacing", 0.8f, 2f, () => S.GameTextLineSpacing, v => S.GameTextLineSpacing = v, then: GameFontApplier.RequestResize);
            Slider(own, "Level stats size", 0.4f, 1.5f, () => S.GameStatsScale, v => S.GameStatsScale = v, then: GameFontApplier.RequestResize);

            c = Card(p, "Elements");
            foreach (var e in Elements) if (!GameUiLayout.IsResultsKey(e.Key)) Element(c, e.Key, e.Label, e.Text);
            C.SubPage(c, "Judgements", b =>
            {
                var card = Card(b, null);
                Slider(card, "Size", 0.5f, 3f, () => S.GameJudgementScale, v => S.GameJudgementScale = v, then: GameFontApplier.RequestResize);
                GameWeight(card, "judgement");
                Note(b, "Hidden or shown on the Hide UI page.");
            });
            C.SubPage(c, "Level Name", LevelName);
            C.SubPage(c, "Error Meter", ErrorMeter);

            c = Card(p, "Results Screen",
                "Custom detailed results replaces the game's single block\n"
                + "with one placeable field each.\n"
                + "It follows the game's own \"detailed results\" setting:\n"
                + "with that off, neither is shown.");
            Toggle(c, "Custom detailed results", () => S.CustomResults, v => S.CustomResults = v);
            Button(c, "Edit results on screen", () => TopazMenu.Shell.EditLayout(GameUiEditor.OpenResults, () => GameUiEditor.IsActive));
            Slider(c, "Field spacing", 60f, 900f, () => S.ResultsFieldWidth, v => S.ResultsFieldWidth = v, "0", 5f);
            foreach (var e in Elements) if (GameUiLayout.IsResultsKey(e.Key)) Element(c, e.Key, e.Label, e.Text);
            var fields = C.When(c, () => S.CustomResults);
            foreach (var def in ResultsFields.All)
            {
                var d = def;
                C.ToggleSubPage(fields, d.Label, Bind(() => !(S.ResultsFieldFor(d.Key)?.Hidden ?? false),
                    v => S.ResultsFieldFor(d.Key, create: true).Hidden = !v), b => ResultsFieldPage(b, d));
            }
        }

        private static void Element(VisualElement p, string key, string label, bool text)
        {
            Action moved = () => GameUiLayout.ApplyOne(key);
            Func<GameUiOverride> get = () => GameUiLayout.GetOverride(key, false), make = () => GameUiLayout.GetOverride(key, true);
            C.ToggleSubPage(p, label, Bind(() => !(get()?.Hidden ?? false), v => make().Hidden = !v, () => { moved(); Apply(); }), b =>
            {
                var c = Card(b, null);
                // Canvas units: a 1920×1080 canvas with room to push a piece off it.
                Slider(c, "Position X", -1500f, 1500f, () => get()?.OffX ?? 0f, v => make().OffX = v, "0", then: moved);
                Slider(c, "Position Y", -1500f, 1500f, () => get()?.OffY ?? 0f, v => make().OffY = v, "0", then: moved);
                Slider(c, "Scale", 0.1f, 5f, () => get()?.Scale ?? 1f, v => make().Scale = v, then: moved);
                Slider(c, "Rotation", 0f, 360f, () => get()?.Rotation ?? 0f, v => make().Rotation = v, "0", 1f, moved);
                if (text)
                {
                    GameWeight(c, key);
                    Pick(c, "Align", Aligns, () => { int a = get()?.Align ?? -1; return a >= 0 ? a : (int)TextAlign.Center; },
                         v => make().Align = v, () => { moved(); Apply(); });
                }
                C.DangerButton(c, "Reset to default", () => { GameUiLayout.ResetToDefault(key); Apply(); });
            });
        }

        private static void GameWeight(VisualElement p, string key)
        {
            var weights = S.GameTextUseOverlayFont ? Weights(S.GameFontName) : null;
            if (weights == null || weights.Count < 2) return;
            weights.Insert(0, "");
            C.Dropdown(p, "Weight", Facet.Bind.To(
                () => weights.FirstOrDefault(w => string.Equals(w, S.GameUiWeightFor(key), StringComparison.OrdinalIgnoreCase)) ?? "",
                w => { S.SetGameUiWeight(key, w); Fonted(); }), weights, w => w == "" ? Loc.T("Auto") : w);
        }

        private static void LevelName(VisualElement b)
        {
            Action moved = () => Overlay.Instance?.ApplyLevelNameTransform();
            var c = Card(b, null);
            // Dead while the game keeps its own font: the title follows that.
            if (S.GameTextUseOverlayFont) Toggle(c, "Use overlay font", () => S.LevelNameUseOverlayFont, v => S.LevelNameUseOverlayFont = v);
            else Note(c, "Game text uses the game's own font, and the song title follows it.");
            Slider(c, "Position X", -500f, 500f, () => S.LevelNameX, v => S.LevelNameX = v, "0", 1f, moved);
            Slider(c, "Position Y", -500f, 500f, () => S.LevelNameY, v => S.LevelNameY = v, "0", 1f, moved);
            Slider(c, "Scale", 0.1f, 3f, () => S.LevelNameScale, v => S.LevelNameScale = v, then: moved);
            GameWeight(c, "levelname");
            Note(b, "Hidden or shown on the Hide UI page.");
        }

        private static void ErrorMeter(VisualElement b)
        {
            var c = Card(b, null);
            Toggle(c, "Override position", () => S.GameErrorMeterOverride, v => S.GameErrorMeterOverride = v);
            // Past 0–1, so the meter can be pushed off the screen.
            Slider(c, "Position X", -0.5f, 1.5f, () => S.GameErrorMeterX, v => S.GameErrorMeterX = v);
            Slider(c, "Position Y", -0.5f, 1.5f, () => S.GameErrorMeterY, v => S.GameErrorMeterY = v);
            Slider(c, "Scale", 0.1f, 5f, () => S.GameErrorMeterScale, v => S.GameErrorMeterScale = v);
            C.DangerButton(c, "Reset to default", () => { GameUiLayout.ResetMeter(); Apply(); });
            Note(b, "Hidden or shown on the Hide UI page.");
        }

        private static void ResultsFieldPage(VisualElement b, ResultsFields.FieldDef d)
        {
            Func<ResultsField> get = () => S.ResultsFieldFor(d.Key), make = () => S.ResultsFieldFor(d.Key, create: true);
            // NaN is "never moved": the field's built-in place.
            Func<float?, float, float> or = (v, def) => v.HasValue && !float.IsNaN(v.Value) ? v.Value : def;
            var c = Card(b, null);
            C.Text(c, "Label", Bind(() => get()?.Label ?? "", v => make().Label = v));
            Slider(c, "X", 0f, 1f, () => or(get()?.X, d.X), v => make().X = v);
            Slider(c, "Y", 0f, 1f, () => or(get()?.Y, d.Y), v => make().Y = v);
            Slider(c, "Scale", 0.25f, 4f, () => get()?.Scale ?? 1f, v => make().Scale = v);
            Slider(c, "Rotation", 0f, 360f, () => get()?.Rotation ?? 0f, v => make().Rotation = v, "0", 1f);
            Slider(c, "Spacing (0 = default)", 0f, 900f, () => get()?.Width ?? 0f, v => make().Width = v, "0", 5f);
            Pick(c, "Label align", Aligns, () => get()?.LabelAlign ?? 0, v => make().LabelAlign = v);
            Pick(c, "Value align", Aligns, () => get()?.ValueAlign ?? 2, v => make().ValueAlign = v);
            c = Card(b, "Color");
            Colour(c, "Label color", () => get()?.LabelColor, v => make().LabelColor = v, Color.white);
            Colour(c, "Value color", () => get()?.ValueColor, v => make().ValueColor = v, Color.white);
            C.DangerButton(Card(b, null), "Reset this field", () =>
            {
                var o = make();
                o.X = float.NaN; o.Y = float.NaN; o.Scale = 1f;
                o.Label = null; o.LabelColor = null; o.ValueColor = null;
                o.LabelAlign = 0; o.ValueAlign = 2; o.Width = 0f;
                Apply();
            });
        }
    }
}
