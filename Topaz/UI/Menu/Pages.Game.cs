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
        // ── Input ────────────────────────────────────────────────────────

        private static void InputPage(VisualElement p)
        {
            Page(p, "Input");
            var c = Card(p, "Menu");
            Toggle(c, "Block game inputs while menu is open", () => S.BlockInputsWhileMenuOpen, v => S.BlockInputsWhileMenuOpen = v,
                   "While this menu is open, your key presses and clicks do not reach the game.",
                   () => { Apply(); TopazMenu.Shell.ApplyLook(); });

            // Each feature's switch carries its name and leads the rows it owns; the card needs no title of its own.
            c = Group(Card(p, null), "Key Limiter", Bind(() => S.KeyLimiterEnabled, v => S.KeyLimiterEnabled = v),
                      "Only the keys you allow here reach the game while you play; every other key is ignored.");
            Toggle(c, "Use Key Viewer keys (active preset)", () => S.KeyLimiterUseKvKeys, v => S.KeyLimiterUseKvKeys = v,
                   "Allows exactly the keys of the key viewer preset in use, so you need no list of your own.");
            LimiterKeys(C.When(c, () => !S.KeyLimiterUseKvKeys));

            c = Group(Card(p, null), "Chatter Blocker", Bind(() => S.ChatterBlockerEnabled, v => S.ChatterBlockerEnabled = v),
                      "Ignores a second press of the same key that comes too soon after the first, as a worn key can send.");
            Slider(c, "Threshold", 1f, 200f, () => S.ChatterThresholdMs, v => S.ChatterThresholdMs = Mathf.RoundToInt(v), "0' ms'", 1f,
                   help: "A repeat press of a key within this time is ignored.");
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

        private const string GameSettingNote =
            "This is the game's own setting. Changing it here turns on the game's Competitive Mode, which it needs.";

        private static void HideUi(VisualElement p)
        {
            Page(p, "Hide UI", Bind(() => S.HideUiEnabled, v => S.HideUiEnabled = v));
            // The header's switch is the page's master; this one picks everything over the single parts below.
            Toggle(Card(p, null), "Hide everything", () => S.HideAllUI, v => S.HideAllUI = v,
                   "Hides all of the game's own UI, and Topaz's overlay and key viewer too, while you play. Turn it off to pick single parts below.");

            // Hiding everything leaves nothing to choose below it.
            var some = C.When(p, () => !S.HideAllUI);
            var c = Card(some, "Individual");
            Toggle(c, "Hit error meter", () => S.HideHitmeter, v => S.HideHitmeter = v,
                   "The game's bar that marks how early or late each hit was.");
            Toggle(c, "Autoplay text", () => S.HideAutoplayText, v => S.HideAutoplayText = v);
            Toggle(c, "Autoplay icon", () => S.HideAutoplayIcon, v => S.HideAutoplayIcon = v);
            Toggle(c, "No-Fail", () => S.HideNoFail, v => S.HideNoFail = v);
            Toggle(c, "Difficulty", () => S.HideDifficulty, v => S.HideDifficulty = v);
            Toggle(c, "Song title", () => S.HideLevelName, v => S.HideLevelName = v,
                   "The song and artist name the game shows at the top of the screen.");
            Toggle(c, "Beta build text", () => S.HideBetaBuild, v => S.HideBetaBuild = v,
                   "The line with the game's version number that beta builds show in a corner.");
            Toggle(c, "Autoplay controls", () => S.HideControlsTip, v => S.HideControlsTip = v);

            c = Card(some, "Judgements");
            if (GameJudgements.BuiltIn)
            {
                Pick(c, "Hide judgements", GameJudgements.PresetNames, () => GameJudgements.Hide, v => GameJudgements.Hide = v,
                     help: "Which of the judgement words that pop up at each hit the game leaves out.");
                Note(c, GameSettingNote);
            }
            // Beside the game's preset: only the kinds it leaves showing, which it can't hide one by one.
            VisualElement Under(VisualElement q, int preset) => GameJudgements.BuiltIn ? C.When(q, () => GameJudgements.Hide < preset) : q;
            var on = Group(Under(c, 5), GameJudgements.BuiltIn ? "Also hide" : "Hide judgements",
                           Bind(() => S.HideJudgementsEnabled, v => S.HideJudgementsEnabled = v),
                           "Hides the judgement words you switch on below when they pop up at a hit.");
            if (!GameJudgements.BuiltIn) Toggle(on, "All judgements", () => S.HideJudgementsAll, v => S.HideJudgementsAll = v);
            var each = GameJudgements.BuiltIn ? on : C.When(on, () => !S.HideJudgementsAll);
            Toggle(Under(each, 2), "Perfects", () => S.HideJudgementsPerfect, v => S.HideJudgementsPerfect = v);
            if (Margins.SplitPerfect)
                Toggle(Under(each, 1), "XPerfects", () => S.HideJudgementsXPerfect, v => S.HideJudgementsXPerfect = v);
            Toggle(Under(each, 3), "E/LPerfects", () => S.HideJudgementsELPerfect, v => S.HideJudgementsELPerfect = v);
            Toggle(Under(each, 4), "Early/Late", () => S.HideJudgementsEarlyLate, v => S.HideJudgementsEarlyLate = v);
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
            Page(p, "Layout");
            var c = Card(p, null);
            Button(c, "Edit UI on screen", () => TopazMenu.Shell.EditLayout(GameUiEditor.Open, () => GameUiEditor.IsActive), "Edit",
                   "Closes this menu and lets you drag each part of the game's UI to where you want it.");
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
                    w => { S.GameTextTitleWeight = w; Fonted(); }), weights, WeightName, o => o.Tooltip = "How thick the letters of the song title are.");
            });
            Slider(own, "Game text size", 0.4f, 1.5f, () => S.GameTextScale, v => S.GameTextScale = v, then: GameFontApplier.RequestResize,
                   help: "Makes the game's own texts, such as the countdown and the results, bigger or smaller.");
            Slider(own, "Line spacing", 0.8f, 2f, () => S.GameTextLineSpacing, v => S.GameTextLineSpacing = v, then: GameFontApplier.RequestResize,
                   help: "The space between the lines of a game text that has more than one line.");
            Slider(own, "Level stats size", 0.4f, 1.5f, () => S.GameStatsScale, v => S.GameStatsScale = v, then: GameFontApplier.RequestResize);

            c = Card(p, "Elements");
            foreach (var e in Elements) if (!GameUiLayout.IsResultsKey(e.Key)) Element(c, e.Key, e.Label, e.Text);
            C.SubPage(c, "Judgements", b =>
            {
                var card = Card(b, null);
                if (GameJudgements.BuiltIn)
                {
                    Slider(card, "Size", GameJudgements.MinScale, GameJudgements.MaxScale, () => GameJudgements.Scale,
                           v => GameJudgements.Scale = v, step: GameJudgements.ScaleStep);
                    Note(card, GameSettingNote);
                }
                else Slider(card, "Size", 0.5f, 3f, () => S.GameJudgementScale, v => S.GameJudgementScale = v, then: GameFontApplier.RequestResize);
                GameWeight(card, "judgement");
            });
            C.SubPage(c, "Level Name", LevelName);
            C.SubPage(c, "Error Meter", ErrorMeter);

            c = Card(p, "Results Screen");
            Button(c, "Edit results on screen", () => TopazMenu.Shell.EditLayout(GameUiEditor.OpenResults, () => GameUiEditor.IsActive), "Edit",
                   "Closes this menu and lets you drag each part of the results screen to where you want it.");
            foreach (var e in Elements) if (GameUiLayout.IsResultsKey(e.Key)) Element(c, e.Key, e.Label, e.Text);
            // Last in the card: its switch leads the fields it owns, like the element switches above it.
            var fields = Group(c, "Custom detailed results", Bind(() => S.CustomResults, v => S.CustomResults = v),
                "Custom detailed results replaces the game's single block\n"
                + "with one placeable field each.\n"
                + "It follows the game's own \"detailed results\" setting:\n"
                + "with that off, neither is shown.");
            Slider(fields, "Field spacing", 60f, 900f, () => S.ResultsFieldWidth, v => S.ResultsFieldWidth = v, "0", 5f,
                   help: "How far apart a field's name and its number sit.");
            foreach (var def in ResultsFields.All)
            {
                var d = def;
                SwitchPage(fields, d.Label, Bind(() => !(S.ResultsFieldFor(d.Key)?.Hidden ?? false),
                    v => S.ResultsFieldFor(d.Key, create: true).Hidden = !v), b => ResultsFieldPage(b, d));
            }
        }

        private static void Element(VisualElement p, string key, string label, bool text)
        {
            Action moved = () => GameUiLayout.ApplyOne(key);
            Func<GameUiOverride> get = () => GameUiLayout.GetOverride(key, false), make = () => GameUiLayout.GetOverride(key, true);
            SwitchPage(p, label, Bind(() => !(get()?.Hidden ?? false), v => make().Hidden = !v, () => { moved(); Apply(); }), b =>
            {
                var c = Card(b, null);
                // Canvas units: a 1920×1080 canvas with room to push a piece off it.
                Slider(c, "Horizontal position", -1500f, 1500f, () => get()?.OffX ?? 0f, v => make().OffX = v, "0", then: moved, help: OffsetXHelp);
                Slider(c, "Vertical position", -1500f, 1500f, () => get()?.OffY ?? 0f, v => make().OffY = v, "0", then: moved, help: OffsetYHelp);
                Slider(c, "Scale", 0.1f, 5f, () => get()?.Scale ?? 1f, v => make().Scale = v, then: moved);
                Slider(c, "Rotation", 0f, 360f, () => get()?.Rotation ?? 0f, v => make().Rotation = v, "0", 1f, moved);
                if (text)
                {
                    GameWeight(c, key);
                    Pick(c, "Align", Aligns, () => { int a = get()?.Align ?? -1; return a >= 0 ? a : (int)TextAlign.Center; },
                         v => make().Align = v, () => { moved(); Apply(); });
                }
                C.DangerButton(c, "Reset to default", () => { GameUiLayout.ResetToDefault(key); Apply(); });
            }, "Switch it off to hide this part of the game's UI. The arrow opens its position, size and rotation.");
        }

        private const string OffsetXHelp = "Moves it left or right from where the game puts it; 0 leaves it there.";
        private const string OffsetYHelp = "Moves it up or down from where the game puts it; 0 leaves it there.";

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
            if (S.GameTextUseOverlayFont) Toggle(c, "Use overlay font", () => S.LevelNameUseOverlayFont, v => S.LevelNameUseOverlayFont = v,
                                                 "Draws the song title in the overlay's font instead of the game text's font.");
            else Note(c, "Game text uses the game's own font, and the song title follows it.");
            Slider(c, "Horizontal position", -500f, 500f, () => S.LevelNameX, v => S.LevelNameX = v, "0", 1f, moved, OffsetXHelp);
            Slider(c, "Vertical position", -500f, 500f, () => S.LevelNameY, v => S.LevelNameY = v, "0", 1f, moved, OffsetYHelp);
            Slider(c, "Scale", 0.1f, 3f, () => S.LevelNameScale, v => S.LevelNameScale = v, then: moved);
            GameWeight(c, "levelname");
        }

        private static void ErrorMeter(VisualElement b)
        {
            var c = Card(b, null);
            var on = Group(c, "Override position", Bind(() => S.GameErrorMeterOverride, v => S.GameErrorMeterOverride = v),
                           "Puts the game's hit error meter where you set it below instead of where the game puts it.");
            // Past 0–100%, so the meter can be pushed off the screen.
            Percent(on, "Horizontal position", () => S.GameErrorMeterX, v => S.GameErrorMeterX = v, AcrossHelp, -0.5f, 1.5f);
            Percent(on, "Vertical position", () => S.GameErrorMeterY, v => S.GameErrorMeterY = v, UpHelp, -0.5f, 1.5f);
            Slider(on, "Scale", 0.1f, 5f, () => S.GameErrorMeterScale, v => S.GameErrorMeterScale = v);
            C.DangerButton(c, "Reset to default", () => { GameUiLayout.ResetMeter(); Apply(); });
        }

        private static void ResultsFieldPage(VisualElement b, ResultsFields.FieldDef d)
        {
            Func<ResultsField> get = () => S.ResultsFieldFor(d.Key), make = () => S.ResultsFieldFor(d.Key, create: true);
            // NaN is "never moved": the field's built-in place.
            Func<float?, float, float> or = (v, def) => v.HasValue && !float.IsNaN(v.Value) ? v.Value : def;
            var c = Card(b, null);
            C.Text(c, "Label", Bind(() => get()?.Label ?? "", v => make().Label = v));
            Percent(c, "Horizontal position", () => or(get()?.X, d.X), v => make().X = v, AcrossHelp);
            Percent(c, "Vertical position", () => or(get()?.Y, d.Y), v => make().Y = v, UpHelp);
            Slider(c, "Scale", 0.25f, 4f, () => get()?.Scale ?? 1f, v => make().Scale = v);
            Slider(c, "Rotation", 0f, 360f, () => get()?.Rotation ?? 0f, v => make().Rotation = v, "0", 1f);
            Slider(c, "Spacing (0 = default)", 0f, 900f, () => get()?.Width ?? 0f, v => make().Width = v, "0", 5f,
                   help: "How far apart this field's name and number sit; 0 uses Field spacing from the Results Screen card.");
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
