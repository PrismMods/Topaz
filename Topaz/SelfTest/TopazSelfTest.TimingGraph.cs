#if DEBUG
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        /* Feeds the timing graph a made-up run and checks what must not move: the axis and the
           colours. Leaves selftest-graph-0.png and -90.png (flat and turned) for a human to look at. */
        private static IEnumerator TimingGraph()
        {
            var o = Overlay.Instance;
            var s = MainClass.Settings;
            if (o == null) { Check("timing-graph.overlay", false, "no overlay"); yield break; }

            s.ShowOverlay = true;
            s.ShowTimingGraph = true;
            s.TimingGraphBackground = true;
            s.TimingGraphResultsPos = false;
            s.TimingGraphX = 0.5f; s.TimingGraphY = 0.5f;
            s.TimingGraphWidth = 360f; s.TimingGraphHeight = 80f;
            s.TimingGraphScale = 3f; s.TimingGraphRotation = 0f;
            s.TimingGraphBuckets = 80;
            o.GraphPreview = true;
            o.GraphPreviewResults = false;
            try
            {
                o.Offsets.Clear();
                o.ApplyTimingGraph(s);
                yield return null;
                yield return null;

                var win = o.Offsets.Windows;
                Info("timing-graph windows x=" + win.XPerfect + " pure=" + win.Pure + " perfect=" + win.Perfect + " counted=" + win.Counted);
                Check("timing-graph.windows-ordered", win.Pure <= win.Perfect && win.Perfect <= win.Counted && win.Counted >= 25f);
                Color before = o.Offsets.ColorAt(win.Pure + 1f);

                // A bell around +3 ms, then five hits a slow tile would let through past the window.
                var rng = new System.Random(7);
                int fed = 0;
                for (int i = 0; i < 600; i++)
                {
                    float ms = 3f + (float)(rng.NextDouble() + rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 2.0) * 22f;
                    if (Math.Abs(ms) >= win.Counted) continue;
                    o.OnHitOffset(ms, ms < -win.Pure ? Margins.EarlyPerfect : ms > win.Pure ? Margins.LatePerfect : Margins.XPerfect);
                    fed++;
                }
                foreach (float far in new[] { -win.Counted - 15f, -win.Counted - 80f, -win.Counted - 300f })
                    o.OnHitOffset(far, Margins.TooEarly);
                foreach (float far in new[] { win.Counted + 8f, win.Counted + 200f })
                    o.OnHitOffset(far, Margins.TooLate);
                yield return null;

                var counts = o.GraphCounts;
                int sum = 0;
                foreach (int c in counts) sum += c;
                Check("timing-graph.columns", counts.Length == 82, counts.Length.ToString());
                Check("timing-graph.nothing-dropped", sum == fed + 5, sum + " of " + (fed + 5));
                Check("timing-graph.early-end", counts[0] == 3, counts[0].ToString());
                Check("timing-graph.late-end", counts[counts.Length - 1] == 2, counts[counts.Length - 1].ToString());
                Check("timing-graph.range-held", o.Offsets.Windows.Same(win));
                Check("timing-graph.colour-held", o.Offsets.ColorAt(win.Pure + 1f) == before);
                Check("timing-graph.end-colour", o.Offsets.ColorAt(win.Counted + 1f) == Overlay.MarginColorFor(Margins.TooLate));

                yield return Shot("selftest-graph-0.png");
                s.TimingGraphRotation = 90f;
                o.ApplyTimingGraph(s);
                yield return Shot("selftest-graph-90.png");
            }
            finally
            {
                o.GraphPreview = false;
                o.Offsets.Clear();
            }
        }

        private static IEnumerator Shot(string name)
        {
            string path = Path.Combine(MainClass.ModPath, name);
            File.Delete(path);
            yield return null;
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 120 && !File.Exists(path); i++) yield return null;
            Check("timing-graph.shot " + name, File.Exists(path));
        }
    }
}
#endif
