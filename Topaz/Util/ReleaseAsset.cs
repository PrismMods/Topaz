using System;
using System.Collections.Generic;
using System.IO;

namespace Topaz
{
    // Which zip of a release this build takes, and where its entries go.
    internal static class ReleaseAsset
    {
        // [prefix] is PrismModHost.AssetPrefix. "ML-Topaz.zip" must not start with "Topaz": released versions take the first zip that does.
        internal static string Pick(IEnumerable<string> names, string prefix)
        {
            foreach (string name in names)
                if (!string.IsNullOrEmpty(name) && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return name;
            return null;
        }

        /* An entry's path under the folder being updated, null to skip it. UMM's zip is "Topaz/<payload>", or
           "Bismuth/<payload>" in the legacy one, and goes into the mod's folder without that root. MelonLoader's
           goes into the game folder as it is, but only Mods/. */
        internal static string Target(string entry, bool melon)
        {
            string rel = entry.Replace('\\', '/');
            if (melon)
            {
                if (!rel.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase)) return null;
            }
            else foreach (string top in new[] { "Topaz/", "Bismuth/" })
                if (rel.StartsWith(top, StringComparison.OrdinalIgnoreCase)) { rel = rel.Substring(top.Length); break; }
            return rel.Length == 0 || rel.Contains("..") || Path.IsPathRooted(rel) ? null : rel;
        }
    }
}
