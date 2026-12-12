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
