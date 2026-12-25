using UnityEngine;

namespace Topaz.Tests;

// Offline tests: plain checks over Topaz code that runs without the game. Each test throws on failure.
public static class Program
{
    private static readonly List<(string Name, Action Run)> Tests = new()
    {
        ("Each build takes its own zip, whatever the order", () =>
        {
            foreach (var names in new[] { new[] { "ML-Topaz.zip", "Topaz.zip" }, new[] { "Topaz.zip", "ML-Topaz.zip" } })
            {
                Assert.Equal("Topaz.zip", ReleaseAsset.Pick(names, "Topaz"));
                Assert.Equal("ML-Topaz.zip", ReleaseAsset.Pick(names, "ML-Topaz"));
            }
            Assert.Equal(null, ReleaseAsset.Pick(new[] { "Topaz.zip", "Bismuth.zip" }, "ML-Topaz"));   // no ML zip: no update
            Assert.Equal("topaz.ZIP", ReleaseAsset.Pick(new[] { null, "", "Topaz.sha256", "topaz.ZIP" }, "Topaz"));
        }),
        ("A zip entry stays inside what it updates", () =>
        {
            Assert.Equal("Topaz.dll", ReleaseAsset.Target("Topaz/Topaz.dll", melon: false));
            Assert.Equal("Resources/a.ttf", ReleaseAsset.Target("Bismuth\\Resources\\a.ttf", melon: false));
            Assert.Equal("Mods/TopazFiles/PrismLib.bundle", ReleaseAsset.Target("Mods/TopazFiles/PrismLib.bundle", melon: true));
            Assert.Equal(null, ReleaseAsset.Target("UserData/Topaz/Settings.xml", melon: true));       // the player's files
            foreach (var bad in new[] { "Topaz/../../evil.dll", "Topaz//evil.dll", "/evil.dll", "Topaz/" })
                Assert.Equal(null, ReleaseAsset.Target(bad, melon: false));
            Assert.Equal(null, ReleaseAsset.Target("Mods/../UserData/Topaz/Settings.xml", melon: true));
        }),
        ("Unity KeyCode and Mathf run without the game", () =>
        {
            Assert.Equal(323, (int)KeyCode.Mouse0);
            Assert.Equal(2, Mathf.RoundToInt(2.5f));
        }),
        ("A retry of the level this scene already swept scans only the HUD", () =>
        {
            var g = new LevelSweepGate();
            Assert.Equal(true, g.NeedsFull("A", isRestart: false, fromCheckpoint: false));
            // Fail -> retry in a custom level: ResetCustomLevel -> scnGame.Play, no Restart.
            Assert.Equal(false, g.NeedsFull("A", isRestart: false, fromCheckpoint: false));
            Assert.Equal(false, g.NeedsFull("A", isRestart: true, fromCheckpoint: false));
            Assert.Equal(false, g.NeedsFull("A", isRestart: false, fromCheckpoint: true));
            Assert.Equal(true, g.NeedsFull("B", isRestart: false, fromCheckpoint: false));
            Assert.Equal(true, g.NeedsFull(null, isRestart: false, fromCheckpoint: false));
            Assert.Equal(true, g.NeedsFull(null, isRestart: false, fromCheckpoint: false));
            g.SceneUnloaded();
            Assert.Equal(true, g.NeedsFull("B", isRestart: false, fromCheckpoint: false));
            // Restart reloads the scene and styles only the HUD, as before; a fail-retry after it is still a retry.
            g.SceneUnloaded();
            Assert.Equal(false, g.NeedsFull("B", isRestart: true, fromCheckpoint: false));
            Assert.Equal(false, g.NeedsFull("B", isRestart: false, fromCheckpoint: false));
        }),
        ("Old judgement settings carry over to the game's presets and scale steps", () =>
        {
            Assert.Equal(0, GameJudgements.PresetFor(false, false, true, true, true));   // every preset hides XPerfects
            Assert.Equal(1, GameJudgements.PresetFor(false, true, false, false, false));
            Assert.Equal(2, GameJudgements.PresetFor(false, true, true, false, true));
            Assert.Equal(3, GameJudgements.PresetFor(false, true, true, true, false));
            Assert.Equal(4, GameJudgements.PresetFor(false, true, true, true, true));
            Assert.Equal(5, GameJudgements.PresetFor(true, false, false, false, false));
            Assert.Equal(0, GameJudgements.ScaleSteps(0.3f));
            Assert.Equal(2, GameJudgements.ScaleSteps(1f));
            Assert.Equal(5, GameJudgements.ScaleSteps(1.8f));
            Assert.Equal(14, GameJudgements.ScaleSteps(9f));
        }),
        ("Timing windows are the game's minimum times and never move with the hits", () =>
        {
            var strict = TimingWindows.For(2, 1f, 1f, xPerfect: true);
            Assert.Equal(40f, strict.Counted);
            Assert.Equal(30f, strict.Perfect);
            Assert.Equal(25f, strict.Pure);          // 20 ms, raised to the game's 25 ms floor
            Assert.Equal(1000f / 60f, strict.XPerfect);
            Assert.Equal(65f, TimingWindows.For(1, 1f, 1f, true).Counted);
            Assert.Equal(91f, TimingWindows.For(0, 1f, 1f, true).Counted);
            Assert.Equal(25f, TimingWindows.For(2, 2f, 2f, true).Counted);   // speed trial shortens, floor holds
            Assert.Equal(0f, TimingWindows.For(2, 1f, 1f, xPerfect: false).XPerfect);

            // Gradient: stops at 0 and at each zone's centre (20.83, 27.5, 35); flat past the window.
            strict.Blend(0f, out int a, out int b, out float t);
            Assert.Equal(0, a); Assert.Equal(0f, t);
            strict.Blend(-27.5f, out a, out b, out t);
            Assert.Equal(2, a); Assert.Equal(3, b); Assert.Equal(0f, t);
            strict.Blend(31.25f, out a, out b, out t);
            Assert.Equal(2, a); Assert.Equal(3, b); Assert.True(Math.Abs(t - 0.5f) < 1e-4f);
            strict.Blend(38f, out a, out b, out t);
            Assert.Equal(3, a); Assert.Equal(3, b);
            strict.Blend(-40.5f, out a, out b, out t);
            Assert.Equal(4, a); Assert.Equal(4, b);
            TimingWindows.For(2, 1f, 1f, false).Blend(0f, out a, out b, out t);   // no split: the centre is a plain perfect
            Assert.Equal(1, a); Assert.Equal(0f, t);
            TimingWindows.For(2, 2f, 1f, true).Blend(10f, out a, out b, out t);   // trial 2: 25/25/25, only XPerfect and perfect left
            Assert.Equal(0, a); Assert.Equal(1, b);
        }),
        ("The suggested offset is the middle of the hits, and needs enough of them", () =>
        {
            // 49 hits around +8 ms and nothing else: one short.
            float[] Hits(int n, float centre) => Enumerable.Range(0, n).Select(i => centre + (i - n / 2) * 0.5f).ToArray();
            Assert.True(!OffsetSuggestion.TryCorrection(Hits(OffsetSuggestion.MinHits - 1, 8f), out _));
            Assert.True(OffsetSuggestion.TryCorrection(Hits(51, 8f), out float ms));
            Assert.Equal(8f, ms);                    // late hits: add to the offset
            Assert.True(OffsetSuggestion.TryCorrection(Hits(51, -12f), out ms));
            Assert.Equal(-12f, ms);
            // Ten wild hits barely move it; the mean would have said about 57.
            Assert.True(OffsetSuggestion.TryCorrection(Hits(51, 8f).Concat(Enumerable.Repeat(300f, 10)).ToArray(), out ms));
            Assert.True(ms >= 8f && ms <= 11f);
            Assert.True(!OffsetSuggestion.TryCorrection(Hits(51, 0.3f), out _));   // already centred
            // Even count: halfway between the two in the middle.
            Assert.True(OffsetSuggestion.TryCorrection(Enumerable.Repeat(4f, 25).Concat(Enumerable.Repeat(6f, 25)).ToArray(), out ms));
            Assert.Equal(5f, ms);
        }),
        ("A suggested offset stays until it is used or ignored", () =>
        {
            var o = new HeldOffset();
            o.Enter("a");
            Assert.True(!o.TryGet(0, "mac", out _));
            o.Suggest(8f, 20, "mac");
            Assert.True(o.TryGet(20, "mac", out float ms) && ms == 8f);
            o.Enter("a"); o.Enter(null);                                   // a retry, and before the game knows its level
            Assert.True(o.TryGet(20, "mac", out ms) && ms == 8f);
            Assert.True(o.TryGet(25, "mac", out ms) && ms == 3f);          // the player moved the offset 5 of the 8 themself
            Assert.True(!o.TryGet(28, "mac", out _));                      // and then all of it
            Assert.True(!o.TryGet(20, "headphones", out _));               // offsets belong to one audio device
            o.Suggest(-4f, 20, "mac");
            Assert.True(o.TryGet(20, "mac", out ms) && ms == -4f);         // newer hits replace it
            o.Use();
            Assert.True(!o.TryGet(20, "mac", out _));
            o.Suggest(6f, 20, "mac");
            Assert.True(o.TryGet(20, "mac", out ms) && ms == 6f);          // used, not turned off
            o.Ignore();
            Assert.True(!o.TryGet(20, "mac", out _));
            o.Suggest(6f, 20, "mac"); o.Enter("a");
            Assert.True(!o.TryGet(20, "mac", out _));                      // not again on this level
            o.Enter("b");
            Assert.True(!o.TryGet(20, "mac", out _));
            o.Suggest(6f, 20, "mac");
            Assert.True(o.TryGet(20, "mac", out _));
            o.Enter("c");
            Assert.True(!o.TryGet(20, "mac", out _));                      // another level's hits say nothing here
        }),
        ("The autoplay label keeps its share of the screen's width at every window shape", () =>
        {
            const float Wide = 16000f / 9f;   // the HUD canvas at 16:9; 1600 at 16:10
            float Middle(float off, float centre, ref float width, float now) => (centre + HudWidth.Refit(off, centre, ref width, now)) / now;
            void Near(float expected, float actual, string what) => Assert.True(Math.Abs(expected - actual) < 0.001f, what + ": " + actual);

            // Saved before widths were: by its place, one made at 16:10 for the middle. Korean, then a short text.
            float w = 0f;
            Near(0.5f, Middle(653.498f, 146.95f, ref w, Wide), "a centred label at 16:9");
            Near(Wide, w, "the width it now fits");
            w = 0f; Near(0.49f, Middle(650f, 133f, ref w, Wide), "the default in another language");
            w = 0f; Assert.Equal(653.498f, HudWidth.Refit(653.498f, 146.95f, ref w, 1600f), "nothing moves at 16:10");
            // Any other old place was made for the window it is seen in.
            w = 0f; Assert.Equal(742f, HudWidth.Refit(742f, 147f, ref w, Wide), "centred by hand at 16:9");
            Near(Wide, w, "and that is its width");

            // There and back, as the window changes.
            float off = 653.5f; w = 1600f;
            foreach (float now in new[] { Wide, 2400f, 1333.3f, 1600f }) { off = HudWidth.Refit(off, 146.95f, ref w, now); Near(800.45f / 1600f, (146.95f + off) / now, "at " + now); }
            Near(653.5f, off, "back at 16:10");

            // Just made: it fits the window it is made in, wherever it is.
            w = -1f; Assert.Equal(650f, HudWidth.Refit(650f, 147f, ref w, Wide), "a new one stays put");
            Near(Wide, w, "a new one's width");
            // Not moved: the game's own place, at every width.
            w = 1600f; Assert.Equal(0f, HudWidth.Refit(0f, 147f, ref w, Wide), "not moved");
        }),
    };

    public static int Main()
    {
        int fail = 0;
        foreach (var (name, run) in Tests)
        {
            try
            {
                run();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception e)
            {
                fail++;
                Console.WriteLine("FAIL " + name + " - " + e.GetType().Name + ": " + e.Message);
            }
        }
        Console.WriteLine(fail == 0 ? "ALL PASS" : fail + " FAILED");
        return fail == 0 ? 0 : 1;
    }
}
