namespace Topaz.Tests;

public sealed class AssertFailed(string message) : Exception(message);

public static class Assert
{
    public static void True(bool ok, string what = "expected true")
    {
        if (!ok) throw new AssertFailed(what);
    }

    public static void Equal<T>(T expected, T actual, string what = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new AssertFailed((what == null ? "" : what + ": ") + "expected <" + expected + ">, got <" + actual + ">");
    }
}
