#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // The check groups, in run order. A marker line names one; an empty marker runs them all.
        // The runner wraps every body in Guard, so no group needs to restore settings itself.
        internal static readonly List<(string Name, Func<IEnumerator> Body)> Groups = new List<(string Name, Func<IEnumerator> Body)>
        {
            ("harness", Harness),
            ("kv-shim", KvShim),
            ("layout-nudge", LayoutNudge),
            ("planet-colors", PlanetColorsTest),
            ("timing-graph", TimingGraph),
            ("offset-pause", OffsetPaused),
            ("editor-rings", EditorRings),   // from here on the game is in the editor
            ("offset", SuggestedOffset),
        };

        private static IEnumerator Harness()
        {
            Check("harness.runs", true);
            yield break;
        }
    }
}
#endif
