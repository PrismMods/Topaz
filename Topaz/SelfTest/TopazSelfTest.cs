#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // The check groups, in run order. A marker line names one; an empty marker runs them all.
        internal static readonly List<(string Name, Func<IEnumerator> Body)> Groups = new List<(string Name, Func<IEnumerator> Body)>
        {
            // Inside Guard so every run also takes and puts back a settings snapshot.
            ("harness", () => Guard(Harness)),
        };

        private static IEnumerator Harness()
        {
            Check("harness.runs", true);
            yield break;
        }
    }
}
#endif
