// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/KvExternalDriver.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace TopazKv.Features.KeyViewer;
/// <summary>For external replay drivers (TUFReplay-Renderer): while active, the driver's clock and key edges replace the wall clock and the real keyboard.</summary>
public static class KvExternalDriver {
    private static readonly object gate = new();
    public static bool Active { get; private set; }
    /// <summary>Enters driver mode. <paramref name="clockSeconds"/> is a monotonic clock in seconds, any origin. Main thread only.</summary>
    public static void Begin(Func<double> clockSeconds) {
        if(clockSeconds == null) return;
        lock(gate) {
            KvClock.SetExternal(clockSeconds);
            KvInputQueue.SetExternalDriver(true);
            Active = true;
        }
    }
    /// <summary>Leaves driver mode and returns the viewer to the wall clock and real input.</summary>
    public static void End() {
        lock(gate) {
            if(!Active) return;
            KvInputQueue.SetExternalDriver(false);
            KvClock.ClearExternal();
            Active = false;
        }
    }
    /// <summary>Injects one key edge, timestamped on the driver clock at the moment of the call.</summary>
    public static void Key(KeyCode key, bool down) {
        if(!Active) return;
        KvInputQueue.PushExternal(key, down);
    }
}
