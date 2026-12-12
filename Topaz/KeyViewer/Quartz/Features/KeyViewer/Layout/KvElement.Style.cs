// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/Layout/KvElement.Style.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
namespace TopazKv.Features.KeyViewer.Layout;
internal sealed partial class KvElement {
    // Place, binding and content stay with the element; every other field is its look.
    private static readonly HashSet<string> NotStyle = new(StringComparer.Ordinal) {
        "dx", "dy", "width", "height", "zIndex", "hidden", "count", "displayText", "statType", "ghostKey",
        "quartzFoot", "quartzPressedText", "quartzCountInTotal", "quartzPerKeyKps",
    };
    internal JObject CopyStyle() {
        JObject style = [];
        foreach(JProperty p in Raw.Properties())
            if(!NotStyle.Contains(p.Name)) style[p.Name] = p.Value.DeepClone();
        return style;
    }
    // A field the source left unset is removed, so the target falls back to the same default.
    internal void PasteStyle(JObject style) {
        JObject outer = Container;
        bool nested = !ReferenceEquals(outer, Raw);
        List<string> stale = [];
        foreach(JProperty p in Raw.Properties())
            if(!NotStyle.Contains(p.Name) && style[p.Name] == null) stale.Add(p.Name);
        foreach(string key in stale) {
            Raw.Remove(key);
            if(nested) outer.Remove(key);
        }
        foreach(JProperty p in style.Properties()) {
            Raw[p.Name] = p.Value.DeepClone();
            if(nested && outer[p.Name] != null) outer[p.Name] = p.Value.DeepClone();
        }
    }
}
