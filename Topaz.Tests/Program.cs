using UnityEngine;

namespace Topaz.Tests;

// Offline tests: plain checks over Topaz code that runs without the game. Each test throws on failure.
public static class Program
{
    private static readonly List<(string Name, Action Run)> Tests = new()
    {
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
