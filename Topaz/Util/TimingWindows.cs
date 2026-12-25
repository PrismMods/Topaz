using System;

namespace Topaz
{
    /* The game's minimum judgement windows in real milliseconds (scrMisc.GetMinimumTimes, desktop
       branch). A window is an angle, but never shorter than these times, so on fast tiles they are
       the window. On slow tiles the angle is longer and a hit past Counted can still land: the
       timing graph puts those in its two end columns. Runs without the game (Topaz.Tests). */
    internal struct TimingWindows
    {
        internal float XPerfect, Pure, Perfect, Counted;

        // difficulty is the game's Difficulty value: 0 Lenient, 1 Normal, 2 Strict.
        internal static TimingWindows For(int difficulty, float speedTrial, float pitch, bool xPerfect)
        {
            float trial = speedTrial > 0f ? speedTrial : 1f;
            var w = new TimingWindows
            {
                Counted = Math.Max((difficulty == 0 ? 91f : difficulty == 2 ? 40f : 65f) / trial, 25f),
                Perfect = Math.Max(30f / trial, 25f),
                Pure    = Math.Max(20f / trial, 25f),
            };
            // XPerfect is 1/60 s measured at pitch 1, so it gets shorter in real time as pitch rises.
            w.XPerfect = xPerfect ? Math.Min(w.Pure, 1000f / 60f / (pitch > 0f ? pitch : 1f)) : 0f;
            return w;
        }

        /* Where an offset sits on the colour gradient: zones a and b to blend, t of the way to b.
           Zones: 0 XPerfect, 1 perfect, 2 early/late perfect, 3 early/late, 4 past the counted window.
           One stop per zone, at its centre (the innermost at 0); a zone the floors folded away has none.
           Zone 4 is flat, so the graph's end columns stand apart. */
        internal void Blend(float ms, out int a, out int b, out float t)
        {
            float x = Math.Abs(ms);
            a = b = 4; t = 0f;
            if (x > Counted) return;
            int prev = -1; float prevAt = 0f, lo = 0f;
            for (int z = 0; z < 4; z++)
            {
                float hi = z == 0 ? XPerfect : z == 1 ? Pure : z == 2 ? Perfect : Counted;
                if (hi > lo)
                {
                    float at = prev < 0 ? 0f : (lo + hi) / 2f;
                    if (prev >= 0 && x < at) { a = prev; b = z; t = (x - prevAt) / (at - prevAt); return; }
                    prev = z; prevAt = at;
                }
                lo = hi;
            }
            a = b = prev < 0 ? 3 : prev;
        }

        internal bool Same(TimingWindows o)
            => XPerfect == o.XPerfect && Pure == o.Pure && Perfect == o.Perfect && Counted == o.Counted;
    }
}
