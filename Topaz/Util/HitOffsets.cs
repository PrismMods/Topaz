using System;
using System.Collections.Generic;
using UnityEngine;

namespace Topaz
{
    /* Per-hit timing offsets for the attempt, in milliseconds, captured each hit from a
       prefix on scrController.UpdateHitErrorMeter (see HitTimingPatch — NOT from the meter
       itself, which is skipped entirely when the player hides it). Feeds both the timing
       row and the timing graph, so the conversion and the sign live in one place.

       Cleared per attempt (OnAttempt), not per level — the graph shows the run you are
       playing, the way osu! shows the play you just finished. */
    internal class HitOffsets
    {
        private readonly List<float> _ms = new List<float>(512);   // raw, before orientation; see Flip

        // Per-margin running sum and count, indexed by the margin's own value.
        private readonly double[] _sum = new double[Margins.Count];
        private readonly int[] _num = new int[Margins.Count];

        /* What the offset suggestion reads: the player's own judged hits only (a stray early press, a
           miss or autoplay says nothing about the offset), each with the input offset it was made under, so changing that
           mid-run does not count twice. Offsets belong to an audio device; a new one starts over. */
        private readonly List<(float Ms, float Input)> _judged = new List<(float, float)>(512);
        private string _device;

        internal int Count { get { return _ms.Count; } }
        internal bool HasLast { get; private set; }
        internal float LastRawMs { get; private set; }

        internal void Clear()
        {
            _ms.Clear();
            _judged.Clear();
            Array.Clear(_sum, 0, _sum.Length);
            Array.Clear(_num, 0, _num.Length);
            HasLast = false;
            _statsDirty = true;
        }

        internal void Add(float ms, HitMargin margin)
        {
            if (float.IsNaN(ms) || float.IsInfinity(ms)) return;
            _ms.Add(ms);
            int mi = (int)margin;
            if (mi >= 0 && mi < _sum.Length) { _sum[mi] += ms; _num[mi]++; }
            LastRawMs = ms;
            HasLast = true;
            _statsDirty = true;

            if (RDC.auto || margin == Margins.TooEarly || margin == Margins.TooLate) return;
            string device = LevelOffset.Device;
            if (device != _device) { _judged.Clear(); _device = device; }
            _judged.Add((ms, LevelOffset.InputMs));
        }

        /* Real ms to add to the offset so these hits would have been centred, on top of what has
           been applied since they were made. False when there is nothing worth suggesting. */
        internal bool TrySuggest(out float ms)
        {
            ms = 0f;
            if (_judged.Count < OffsetSuggestion.MinHits || LevelOffset.Device != _device) return false;
            float flip = Flip, input = LevelOffset.InputMs, applied = input + LevelOffset.PendingMs;
            var errors = new float[_judged.Count];
            for (int i = 0; i < errors.Length; i++) errors[i] = _judged[i].Ms * flip + _judged[i].Input - applied;
            return OffsetSuggestion.TryCorrection(errors, out ms)
                && Mathf.RoundToInt(input + ms) != Mathf.RoundToInt(input);
        }

        // Oriented so negative reads as early and positive as late.
        internal float LastMs { get { return LastRawMs * Flip; } }
        // Unoriented: read Flip once and multiply, rather than once per hit.
        internal float RawMsAt(int i) { return _ms[i]; }

        /* The raw angle's sign depends on the floor's direction handling, which is awkward to
           pin down statically — so derive it from the data instead. Early-family margins must
           sit on the negative side; if their mean lands positive the axis is mirrored. */
        internal float Flip { get { Rebuild(); return _flip; } }

        private bool _statsDirty = true;
        private float _flip = 1f;
        private TimingWindows _win;
        // Indexed zone * 2 + (late ? 1 : 0), zones as TimingWindows.Blend numbers them.
        private static readonly HitMargin[] ZoneMargins =
        {
            Margins.XPerfect, Margins.XPerfect, Margins.PerfectMinus, Margins.PerfectPlus,
            Margins.EarlyPerfect, Margins.LatePerfect, Margins.VeryEarly, Margins.VeryLate,
            Margins.TooEarly, Margins.TooLate,
        };
        private readonly Color[] _zoneColors = new Color[ZoneMargins.Length];

        /* The windows the graph's axis and every colour are built on. Read from the game, never
           from the hits, so neither moves while a run fills in. */
        internal TimingWindows Windows { get { Rebuild(); return _win; } }

        private void Rebuild()
        {
            if (!_statsDirty) return;
            _statsDirty = false;

            double earlySum = 0, lateSum = 0;
            int earlyN = 0, lateN = 0;
            for (int mi = 0; mi < _sum.Length; mi++)
            {
                var m = (HitMargin)mi;
                if (m == Margins.TooEarly || m == Margins.VeryEarly || m == Margins.EarlyPerfect)
                { earlySum += _sum[mi]; earlyN += _num[mi]; }
                else if (m == Margins.TooLate || m == Margins.VeryLate || m == Margins.LatePerfect)
                { lateSum += _sum[mi]; lateN += _num[mi]; }
            }

            // Only re-decide orientation when both sides have evidence; otherwise keep the
            // last verdict so the axis cannot flip back and forth early in a run.
            if (earlyN > 0 && lateN > 0)
                _flip = (earlySum / earlyN) > (lateSum / lateN) ? -1f : 1f;

            _win = CurrentWindows();
            for (int i = 0; i < _zoneColors.Length; i++)
                _zoneColors[i] = Overlay.MarginColorFor(ZoneMargins[i]);
        }

        // Difficulty, speed trial and pitch as the game has them now; Normal at 1x when one is missing.
        private static TimingWindows CurrentWindows()
        {
            int difficulty = 1;
            float trial = 1f, pitch = 1f;
            try
            {
                var d = GameCompat.Get(null, "difficulty", typeof(GCS));
                if (d != null) difficulty = Convert.ToInt32(d);
                var t = GameCompat.Get(null, "currentSpeedTrial", typeof(GCS));
                if (t != null) trial = Convert.ToSingle(t);
                var c = scrConductor.instance;
                if (c != null && c.song != null) pitch = c.song.pitch;
            }
            catch { }
            return TimingWindows.For(difficulty, trial, pitch, Margins.SplitPerfect);
        }

        /* Colour for a point on the oriented ms axis: a gradient through the judgement colours,
           pinned to the game's minimum windows so it never moves with the hits. */
        internal Color ColorAt(float ms)
        {
            Rebuild();
            int late = ms > 0f ? 1 : 0;
            _win.Blend(ms, out int a, out int b, out float t);
            return Color.Lerp(_zoneColors[a * 2 + late], _zoneColors[b * 2 + late], t);
        }

        /* The hit's angular offset, computed exactly as scrController.UpdateHitErrorMeter
           does: planet.cachedAngle - planet.targetExitAngle, negated on a CCW floor. Worked
           out here rather than read from the error meter because the meter's own path returns
           early when the player has it switched off — and then there is no data at all. */
        internal static bool TryAngle(scrFloor hitFloor, scrPlanet planet, out float angleDiff)
        {
            angleDiff = 0f;
            if (planet == null || hitFloor == null) return false;
            try
            {
                angleDiff = (float)(planet.cachedAngle - GameCompat.TargetExitAngle(planet));
                if (hitFloor.isCCW) angleDiff = -angleDiff;
                return !float.IsNaN(angleDiff) && !float.IsInfinity(angleDiff);
            }
            catch { return false; }
        }

        /* Angle to milliseconds, the same conversion the game does for its own ms readout:
           ms = angle * 60000 / (PI * bpm * speed * pitch). Half a rotation (PI) at bpm B is
           one beat, which is 60000/B ms — that identity is the check that this is right.
           Every input is a public field; the game's own rawMsDiff lives in a compiler
           generated closure and is not safely reachable. */
        internal static bool TryToMs(float angleDiff, scrPlanet planet, out float ms)
        {
            ms = 0f;
            if (planet == null) return false;
            try
            {
                var conductor = planet.conductor;
                if (conductor == null) return false;

                double pitch = conductor.song != null ? conductor.song.pitch : 1.0;
                double denom = Math.PI * conductor.bpm * GameCompat.Speed(planet) * pitch;
                if (Math.Abs(denom) < 1e-9) return false;

                ms = (float)(angleDiff * 60000.0 / denom);
                return !float.IsNaN(ms) && !float.IsInfinity(ms);
            }
            catch { return false; }
        }
    }
}
