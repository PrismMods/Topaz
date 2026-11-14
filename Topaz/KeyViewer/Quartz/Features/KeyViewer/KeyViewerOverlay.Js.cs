// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/KeyViewerOverlay.Js.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace TopazKv.Features.KeyViewer;

public static partial class KeyViewerOverlay {
    internal static string JsStatsJson() => JsonConvert.SerializeObject(new {
        kps = pressLog.Count,
        kpsAvg = kpsSamples > 0 ? kpsSum / (float)kpsSamples : 0f,
        kpsMax,
        total = totalCount,
    });

    internal static void JsStats(out int kps, out float kpsAvg, out int max, out int total) {
        kps = pressLog.Count;
        kpsAvg = kpsSamples > 0 ? kpsSum / (float)kpsSamples : 0f;
        max = kpsMax;
        total = totalCount;
    }

    internal static void ResetJsStats() {
        pressLog.Clear();
        kpsMax = 0;
        kpsSum = 0;
        kpsSamples = 0;
        nextKpsSample = 0f;
    }
}
