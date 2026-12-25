using System;
using UnityEngine;
using UnityEngine.UIElements;
using C = Facet.Controls;

namespace Topaz.UI.Menu
{
    internal static partial class Pages
    {
        private static readonly string[] Sides = { "Left", "Right" }, Aligns = { "Left", "Center", "Right" };

        // Every Overlay tab carries the overlay's one switch in its header.
        private static Facet.Bind<bool> OverlayOn => Bind(() => S.ShowOverlay, v => S.ShowOverlay = v);
        private const string OverlayAbout = "The switch on the right turns the whole overlay on or off.";
        private const string AcrossHelp = "Where it sits across the screen: 0% is the left edge, 100% the right edge.";
        private const string UpHelp = "Where it sits up the screen: 0% is the bottom edge, 100% the top edge.";
        private const string NudgeHelp = "Moves it up or down from its usual place.";

        // ── Overlay › Stats ──────────────────────────────────────────────

        private static void Stats(VisualElement p)
        {
            Page(p, "Stats", OverlayOn, OverlayAbout);

            var stats = Card(p, "Stats");
            Stat(stats, "Progress", "progress", () => S.ShowProgress, v => S.ShowProgress = v, "Progress", () => S.ProgressLabel, v => S.ProgressLabel = v,
                 () => S.ProgressPosition, v => S.ProgressPosition = v, () => S.ProgressGradient,
                 help: "How far through the level you are, in percent.");
            Stat(stats, "Accuracy", "acc", () => S.ShowAcc, v => S.ShowAcc = v, "Accuracy", () => S.AccLabel, v => S.AccLabel = v,
                 () => S.AccPosition, v => S.AccPosition = v, () => S.AccGradient,
                 help: "How accurate your hits have been so far, in percent.");
            Stat(stats, "X-Accuracy", "xacc", () => S.ShowXAcc, v => S.ShowXAcc = v, "XAccuracy", () => S.XAccLabel, v => S.XAccLabel = v,
                 () => S.XAccPosition, v => S.XAccPosition = v, () => S.XAccGradient,
                 "Use colors from Accuracy", () => S.XAccUseAccGradient, v => S.XAccUseAccGradient = v,
                 help: "A stricter accuracy that only gives full marks for exact Perfect hits.");
            Stat(stats, "X-Score", "xscore", () => S.ShowXScore, v => S.ShowXScore = v, "XScore", () => S.XScoreLabel, v => S.XScoreLabel = v,
                 () => S.XScorePosition, v => S.XScorePosition = v);
            // Its value takes the judgement ramp, so only the label has a colour.
            Stat(stats, "Timing Error", "hiterror", () => S.ShowHitError, v => S.ShowHitError = v, "Timing", () => S.HitErrorLabel, v => S.HitErrorLabel = v,
                 () => S.HitErrorPosition, v => S.HitErrorPosition = v, valueColour: false,
                 help: "How many milliseconds early (-) or late (+) your last hit was.");
            Stat(stats, "BPM", "bpm", () => S.ShowBpm, v => S.ShowBpm = v, "BPM", () => S.BpmLabel, v => S.BpmLabel = v,
                 () => S.BpmPosition, v => S.BpmPosition = v, () => S.BpmGradient,
                 help: "The song's tempo at the tile you are on.");
            Stat(stats, "Tile BPM", "tilebpm", () => S.ShowTileBpm, v => S.ShowTileBpm = v, "TBPM", () => S.TileBpmLabel, v => S.TileBpmLabel = v,
                 () => S.TileBpmPosition, v => S.TileBpmPosition = v, () => S.TileBpmGradient,
                 "Use colors from BPM", () => S.TileBpmUseBpmGradient, v => S.TileBpmUseBpmGradient = v,
                 help: "The tempo you really have to hit at, with the angle between tiles counted in.");
            Stat(stats, "KPS", "kps", () => S.ShowKps, v => S.ShowKps = v, "KPS", () => S.KpsLabel, v => S.KpsLabel = v,
                 () => S.KpsPosition, v => S.KpsPosition = v, () => S.KpsGradient,
                 "Use colors from Tile BPM", () => S.KpsUseTileBpmGradient, v => S.KpsUseTileBpmGradient = v,
                 help: "How many hits per second the level asks for right now (Tile BPM ÷ 60).");
            Stat(stats, "Song Duration", "songduration", () => S.ShowSongDuration, v => S.ShowSongDuration = v, "Song Length", () => S.SongDurationLabel, v => S.SongDurationLabel = v,
                 () => S.SongDurationPosition, v => S.SongDurationPosition = v,
                 help: "How long the song has played and its full length, like 0:31/3:34.");
            Stat(stats, "Level Duration", "levelduration", () => S.ShowLevelDuration, v => S.ShowLevelDuration = v, "Level Length", () => S.LevelDurationLabel, v => S.LevelDurationLabel = v,
                 () => S.LevelDurationPosition, v => S.LevelDurationPosition = v,
                 help: "How long you have played and when the last tile comes, like 0:31/3:34.");
            SwitchPage(stats, "Best %", Bind(() => S.ShowBestProgress, v => S.ShowBestProgress = v), b =>
            {
                var card = Card(b, null);
                StatLabel(card, "Best", () => S.BestLabel, v => S.BestLabel = v);
                Toggle(card, "Show in attempts block", () => S.BestInAttempts, v => S.BestInAttempts = v,
                       "Shows your best next to the attempt counter instead of in a stats panel.");
                // A side only applies while it is a panel row.
                Pick(C.When(card, () => !S.BestInAttempts), "Position", Sides, () => (int)S.BestPosition, v => S.BestPosition = (OverlayPosition)v, help: SideHelp);
                StatColours(Card(b, "Color"), "best", true);
            }, "The furthest you have reached on this level.");
            SwitchPage(stats, "Progress Bar", Bind(() => S.ShowProgressBar, v => S.ShowProgressBar = v), b =>
            {
                var card = Card(b, null);
                Slider(card, "Height", 1f, 24f, () => S.ProgressBarHeight, v => S.ProgressBarHeight = v, "0' px'", 1f, help: "How thick the bar is.");
            }, "A bar that fills up as you move through the level.");

            var text = Card(p, "Text");
            C.Text(text, "Separator text", Bind(() => S.StatSeparator, v => S.StatSeparator = v),
                   o => o.Tooltip = "The characters between a stat's name and its number, such as \" | \".");
            Font(text, "Stats font", () => S.StatsFontName, e => S.StatsFontName = e.Name);
            Weight(text, "Label weight", () => S.EffectiveStatsFont, () => S.StatLabelWeight, v => S.StatLabelWeight = v);
            Weight(text, "Value weight", () => S.EffectiveStatsFont, () => S.StatValueWeight, v => S.StatValueWeight = v);
        }

        // One stat: its switch, and behind the arrow its label, side and colours. `shared` borrows another stat's gradient.
        private static void Stat(VisualElement p, string name, string key, Func<bool> on, Action<bool> setOn,
                                 string def, Func<string> label, Action<string> setLabel, Func<OverlayPosition> side, Action<OverlayPosition> setSide,
                                 Func<ColorGradient> gradient = null, string shared = null, Func<bool> useShared = null, Action<bool> setShared = null,
                                 bool valueColour = true, string help = null)
        {
            SwitchPage(p, name, Bind(on, setOn), b =>
            {
                var card = Card(b, null);
                StatLabel(card, def, label, setLabel);
                Pick(card, "Position", Sides, () => (int)side(), v => setSide((OverlayPosition)v), help: SideHelp);
                var colour = Card(b, "Color");
                // Leading, like the switches of the gradient under it.
                if (shared != null) Left(Toggle(colour, shared, useShared, setShared, "Uses the same colors as that stat instead of its own."));
                if (gradient != null) Gradient(shared == null ? colour : C.When(colour, () => !useShared()), gradient());
                StatColours(colour, key, gradient == null && valueColour);
            }, help);
        }

        private const string SideHelp = "Which stats panel this row sits in: the left one or the right one.";

        // Shows the built-in label while none is stored; that text, or nothing, stores "".
        private static void StatLabel(VisualElement p, string def, Func<string> get, Action<string> set)
            => C.Text(p, "Label", Bind(() => string.IsNullOrEmpty(get()) ? def : get(), v =>
            {
                string t = (v ?? "").Trim();
                set(t.Length == 0 || t == def ? "" : v);
            }), o => o.Tooltip = "The text shown before the number. Leave it empty to use the built-in one.");

        private static void StatColours(VisualElement p, string key, bool value)
        {
            Colour(p, "Label color", () => S.StatColorFor(key)?.Label, c => S.StatColorFor(key, create: true).Label = c, Color.white);
            if (value) Colour(p, "Value color", () => S.StatColorFor(key)?.Value, c => S.StatColorFor(key, create: true).Value = c, Color.white);
        }

        // ── Overlay › Timing ─────────────────────────────────────────────

        private static void Timing(VisualElement p)
        {
            Page(p, "Timing", OverlayOn, OverlayAbout);
            var card = Card(p, null);
            SwitchPage(card, "Timing Scale", Bind(() => S.ShowTimingScale, v => S.ShowTimingScale = v), b =>
            {
                var c = Card(b, null);
                Slider(c, "Y offset", -300f, 300f, () => S.TimingScaleY, v => S.TimingScaleY = v, "0", 1f, help: NudgeHelp);
                Slider(c, "Size", 0.25f, 2f, () => S.TimingScaleSize, v => S.TimingScaleSize = v);
            }, "How wide the next tile's hit window is compared to normal, in percent.");
            SwitchPage(card, "Judgements", Bind(() => S.ShowJudgements, v => S.ShowJudgements = v), b =>
            {
                var c = Card(b, null);
                Slider(c, "Y offset", 0f, 400f, () => S.JudgementsY, v => S.JudgementsY = v, "0", 1f, help: NudgeHelp);
                Slider(c, "Size", 0.25f, 2f, () => S.JudgementsSize, v => S.JudgementsSize = v);
                Slider(c, "Gap", 0f, 60f, () => S.JudgementsGap, v => S.JudgementsGap = v, "0", 1f, help: "The space between one judgement's count and the next.");
            }, "Counts how many of each judgement you have got in this attempt.");
            SwitchPage(card, "Timing Graph", Bind(() => S.ShowTimingGraph, v => S.ShowTimingGraph = v), TimingGraph,
                       "A bar chart of this attempt's hits: early ones on the left, late ones on the right.");
            SwitchPage(card, "Combo Display", Bind(() => S.ShowComboDisplay, v => S.ShowComboDisplay = v), Combo,
                       "Counts your hits in a row; a bad hit starts it again from zero.");
        }

        private static void TimingGraph(VisualElement b)
        {
            var c = Card(b, null);
            Percent(c, "Horizontal position", () => S.TimingGraphX, v => S.TimingGraphX = v, AcrossHelp);
            Percent(c, "Vertical position", () => S.TimingGraphY, v => S.TimingGraphY = v, UpHelp);
            Slider(c, "Width", 120f, 1200f, () => S.TimingGraphWidth, v => S.TimingGraphWidth = v, "0", 10f);
            Slider(c, "Height", 30f, 400f, () => S.TimingGraphHeight, v => S.TimingGraphHeight = v, "0", 5f);
            Slider(c, "Rotation", 0f, 360f, () => S.TimingGraphRotation, v => S.TimingGraphRotation = v, "0", 1f);
            Whole(c, "Buckets", 4, 240, () => S.TimingGraphBuckets, v => S.TimingGraphBuckets = v,
                  "How many bars the graph is cut into: more bars are thinner and show finer detail.");
            Toggle(c, "Background", () => S.TimingGraphBackground, v => S.TimingGraphBackground = v,
                   "Draws a dark box behind the graph so it reads over bright levels.");
            Toggle(c, "Suggest an offset", () => S.TimingGraphSuggestOffset, v => S.TimingGraphSuggestOffset = v,
                   "Shows a small window when your hits run early or late. It shows only after a death, until you use it or click Ignore. Drag its title to move it.");
            C.DangerButton(c, "Reset this level's offset", () => LevelOffset.SetLevel(0));

            var r = Card(b, "Results screen",
                "Give the graph a second place to sit once the level is\n"
                + "cleared. It slides there on completion.\n"
                + "Drag each one in its own editor layer: Overlay for\n"
                + "play, Results for the results screen.");
            var on = Group(r, "Separate results position", Bind(() => S.TimingGraphResultsPos, v => S.TimingGraphResultsPos = v),
                           "Moves the graph to a second place once the level is cleared.");
            Percent(on, "Horizontal position", () => S.TimingGraphResultsX, v => S.TimingGraphResultsX = v, AcrossHelp);
            Percent(on, "Vertical position", () => S.TimingGraphResultsY, v => S.TimingGraphResultsY = v, UpHelp);
            Slider(on, "Results scale", 0.25f, 4f, () => S.TimingGraphResultsScale, v => S.TimingGraphResultsScale = v);
            Slider(on, "Results rotation", 0f, 360f, () => S.TimingGraphResultsRotation, v => S.TimingGraphResultsRotation = v, "0", 1f);
            Slider(on, "Move time", 0f, 2f, () => S.TimingGraphMoveTime, v => S.TimingGraphMoveTime = v, "0.00' s'",
                   help: "How long the graph takes to slide to its results place.");
        }

        private static readonly Color HalfBlack = new Color(0f, 0f, 0f, 0.5f);

        private static void Combo(VisualElement b)
        {
            var c = Card(b, "Main");
            Font(c, "Font", () => S.ComboFontName, e => S.ComboFontName = e.Name);
            Toggle(c, "Count autoplay tiles", () => S.ComboCountAuto, v => S.ComboCountAuto = v,
                   "Tiles the game plays for you add to the combo too.");
            // Only where the game splits Perfect: elsewhere every perfect is the same value.
            if (Margins.SplitPerfect) Toggle(c, "Only XPerfect counts", () => S.ComboXPerfectOnly, v => S.ComboXPerfectOnly = v,
                                               "Only the most exact Perfect keeps the combo going; any other hit starts it again.");
            Slider(c, "Gradient max", 100f, 5000f, () => S.ComboGradientMax, v => S.ComboGradientMax = v, "0", 50f,
                   help: "The combo at which the color reaches the end of its gradient.");
            Slider(c, "Y offset", -200f, 200f, () => S.ComboDisplayY, v => S.ComboDisplayY = v, "0", 1f, help: NudgeHelp);
            Slider(c, "Size", 0.25f, 3f, () => S.ComboDisplaySize, v => S.ComboDisplaySize = v);

            c = Card(b, "Label");
            C.Text(c, "Text", Bind(() => S.ComboDisplayText, v => S.ComboDisplayText = v));
            Slider(c, "Y offset", -100f, 200f, () => S.ComboLabelY, v => S.ComboLabelY = v, "0", 1f, help: NudgeHelp);
            Slider(c, "Size", 0.25f, 3f, () => S.ComboLabelSize, v => S.ComboLabelSize = v);
            Weight(c, "Weight", () => S.EffectiveComboFont, () => S.ComboLabelWeight, v => S.ComboLabelWeight = v);
            Slider(c, "Shadow X", -20f, 20f, () => S.ComboLabelShadowOffsetX, v => S.ComboLabelShadowOffsetX = v, "0.0");
            Slider(c, "Shadow Y", -20f, 20f, () => S.ComboLabelShadowOffsetY, v => S.ComboLabelShadowOffsetY = v, "0.0");
            Colour(c, "Shadow color", () => S.ComboLabelShadowColor, v => S.ComboLabelShadowColor = v, HalfBlack);

            c = Card(b, "Count");
            Slider(c, "Size", 0.25f, 3f, () => S.ComboCountSize, v => S.ComboCountSize = v);
            Weight(c, "Weight", () => S.EffectiveComboFont, () => S.ComboValueWeight, v => S.ComboValueWeight = v, heaviest: true);
            Slider(c, "Shadow X", -20f, 20f, () => S.ComboShadowOffsetX, v => S.ComboShadowOffsetX = v, "0.0");
            Slider(c, "Shadow Y", -20f, 20f, () => S.ComboShadowOffsetY, v => S.ComboShadowOffsetY = v, "0.0");
            Colour(c, "Shadow color", () => S.ComboShadowColor, v => S.ComboShadowColor = v, HalfBlack);

            c = Card(b, "Pulse animation");
            Slider(c, "Y offset", -20f, 50f, () => S.ComboPulseOffsetY, v => S.ComboPulseOffsetY = v, "0.0",
                   help: "How far the number jumps on each hit.");
            Slider(c, "Scale", 0f, 1f, () => S.ComboPulseScale, v => S.ComboPulseScale = v,
                   help: "How much the number grows on each hit; 0 keeps it the same size.");
            Slider(c, "Duration", 0.05f, 1f, () => S.ComboPulseDuration, v => S.ComboPulseDuration = v, "0.00' s'",
                   help: "How long the number takes to settle back after a hit.");

            Gradient(Card(b, "Color"), S.ComboGradient);
        }

        // ── Overlay › Level Info, Display ────────────────────────────────

        private static void LevelInfo(VisualElement p)
        {
            Page(p, "Level Info", OverlayOn, OverlayAbout);
            var c = Card(p, "Attempts");
            Toggle(c, "Show attempts", () => S.ShowAttempts, v => S.ShowAttempts = v,
                   "Counts every try on this level, restarts from a checkpoint included.");
            Toggle(c, "Show full attempts", () => S.ShowFullAttempts, v => S.ShowFullAttempts = v,
                   "Counts only the tries that started from the beginning of the level.");
            Percent(c, "Horizontal position", () => S.AttemptsX, v => S.AttemptsX = v, AcrossHelp);
            Percent(c, "Vertical position", () => S.AttemptsY, v => S.AttemptsY = v, UpHelp);
            Pick(c, "Align", Aligns, () => (int)S.AttemptsAlign, v => S.AttemptsAlign = (TextAlign)v,
                 help: "Which side of the block its lines of text line up on.");
            C.DangerButton(c, "Reset current level", () => Overlay.Instance?.ResetAttempts());
            C.DangerButton(c, "Reset all levels", AttemptsStore.ClearAll);
        }

        private static void Display(VisualElement p)
        {
            Page(p, "Display", OverlayOn, OverlayAbout);
            var c = Card(p, null);
            Slider(c, "Overlay scale", 0.5f, 3f, () => S.Scale, v => S.Scale = v, help: "Makes every stat on the overlay bigger or smaller at once.");
            Slider(c, "Row spacing", -10f, 30f, () => S.StatRowSpacing, v => S.StatRowSpacing = v, "0.0", 0.5f,
                   help: "The space between one stat and the one under it.");
            Whole(c, "Decimal places", 0, 4, () => S.Precision, v => S.Precision = v,
                  "How many digits the stats show after the decimal point, as in 98.76%.");

            c = Card(p, "Font");
            Font(c, "Master font", () => S.FontName, e => S.FontName = e.Name);
            Toggle(c, "Apply master font to all overlays", () => S.OverlayMasterFontEnabled, v => S.OverlayMasterFontEnabled = v,
                   "Uses the master font for the stats, the combo and the key viewer, whatever font each has picked.", Fonted);

            c = Card(p, "Shadow");
            var on = Group(c, "Text shadow", Bind(() => S.OverlayShadowEnabled, v => S.OverlayShadowEnabled = v),
                           "Draws a soft shadow behind the overlay's text so it reads over bright levels.");
            Colour(on, "Color", () => S.OverlayShadowColor, v => S.OverlayShadowColor = v, HalfBlack);

            // Once a tab of its own (page key "overlay.positions", which opens this page now).
            c = Card(p, "Positions");
            Button(c, "Edit positions on screen", TopazMenu.Shell.EditLayout, "Edit",
                   "Closes this menu and lets you drag each part of the overlay to where you want it.");
            C.DangerButton(c, "Reset all positions", () =>
            {
                S.StatusLeftX = 0.005f; S.StatusLeftY = 0.99f;
                S.StatusRightX = 0.995f; S.StatusRightY = 0.99f;
                S.ComboDisplayX = 0.5f; S.ComboDisplayAnchorY = 0.85f; S.ComboDisplayY = 0f;
                S.JudgementsX = 0.5f; S.JudgementsAnchorY = 0f; S.JudgementsY = 0f;
                S.TimingScaleX = 0.5f; S.TimingScaleAnchorY = 0.12f; S.TimingScaleY = 0f;
                S.AttemptsX = 0.77f; S.AttemptsY = 0.05f;
                if (S.Hand != null) S.Hand.X = S.Hand.Y = 0.01f;
                if (S.Foot != null) S.Foot.X = S.Foot.Y = 0.01f;
                Apply();
            });
        }
    }
}
