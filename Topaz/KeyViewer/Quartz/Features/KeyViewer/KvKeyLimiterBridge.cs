// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/KvKeyLimiterBridge.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
namespace TopazKv.Features.KeyViewer;
// The only file that touches the key limiter. It can be off or absent (KeyViewer flavour): check Available first.
internal static class KvKeyLimiterBridge {
    internal const string ModuleId = "keylimiter";
    internal static bool Available => FeatureService.Find(ModuleId) is { Loaded: true };
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static int[] AllowedKeys() {
        Features.KeyLimiter.KeyLimiter.EnsureConf();
        return Features.KeyLimiter.KeyLimiter.Conf?.AllowedKeys;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void SetAllowedKeys(int[] keys) => Features.KeyLimiter.KeyLimiter.SetAllowedKeys(keys);
}
