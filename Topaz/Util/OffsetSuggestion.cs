using System;

namespace Topaz
{
    /* What the timing graph says about the offset: where the middle of the hits sits. The median,
       not the mean, so a few panicked hits do not drag it. Runs without the game (Topaz.Tests). */
    internal static class OffsetSuggestion
    {
        // Fewer hits than this and the median still wanders by a few ms from run to run.
        internal const int MinHits = 50;

        /* errors: each hit's distance from the centre in real ms, late positive. That is also what
           to ADD to the offset. False with too few hits, or when it is under half a millisecond. */
        internal static bool TryCorrection(float[] errors, out float ms)
        {
            ms = 0f;
            if (errors == null || errors.Length < MinHits) return false;
            var a = (float[])errors.Clone();
            Array.Sort(a);
            int mid = a.Length / 2;
            ms = a.Length % 2 == 1 ? a[mid] : (a[mid - 1] + a[mid]) / 2f;
            return Math.Abs(ms) > 0.5f;
        }
    }

    /* The suggestion on screen. It outlives the hits it came from, which a retry wipes: it stays until it is used,
       ignored, or another level is played. `total` is the offset in force and saved, in real ms, so what the player
       changes meanwhile comes off it. */
    internal sealed class HeldOffset
    {
        private string _level, _device;
        private double _ms, _total;
        private bool _ignored;

        // Null while the game does not know its level yet.
        internal void Enter(string level)
        {
            if (level == null || level == _level) return;
            _level = level;
            _ms = 0;
            _ignored = false;
        }

        internal void Suggest(float ms, double total, string device)
        {
            _ms = ms; _total = total; _device = device;
        }

        // False when there is none, or the game's whole milliseconds cannot show what is left of it.
        internal bool TryGet(double total, string device, out float ms)
        {
            ms = (float)(_ms + _total - total);
            return _ms != 0 && !_ignored && device == _device && Math.Abs(ms) > 0.5f;
        }

        internal void Use() => _ms = 0;
        // Quiet until another level is played.
        internal void Ignore() => _ignored = true;
    }
}
