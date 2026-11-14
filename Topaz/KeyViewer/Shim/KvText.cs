using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace TopazKv.Core
{
    // MainCore.Tr's backing: the mirrored key viewer Lang table, then the core keys it uses
    // (Lang/core.*.json, extracted by the mirror script), in Topaz's panel language.
    internal static class KvText
    {
        private static Dictionary<string, string> _en, _ko;

        internal static string Get(string key, string fallback) =>
            key != null && Table().TryGetValue(key, out string s) ? s : fallback;

        internal static bool Has(string key) => key != null && Table().ContainsKey(key);

        private static Dictionary<string, string> Table() =>
            Topaz.Loc.Current == SystemLanguage.Korean
                ? _ko ?? (_ko = Load("ko-KR"))
                : _en ?? (_en = Load("en-US"));

        // The feature table wins over the core subset, as in Quartz.
        private static Dictionary<string, string> Load(string lang)
        {
            var table = new Dictionary<string, string>();
            Merge(table, "Topaz.KvLang.core." + lang + ".json", lang);
            Merge(table, "Topaz.KvLang." + lang + ".json", lang);
            return table;
        }

        private static void Merge(Dictionary<string, string> table, string resource, string lang)
        {
            using (Stream stream = typeof(KvText).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null) { MainCore.Log.Err("missing Lang resource " + resource); return; }
                using (var reader = new StreamReader(stream))
                    if (JObject.Parse(reader.ReadToEnd())[lang] is JObject entries)
                        foreach (var p in entries)
                            if (p.Value.Type == JTokenType.String) table[p.Key] = (string)p.Value;
            }
        }
    }
}
