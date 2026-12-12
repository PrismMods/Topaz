// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/Layout/KvHistory.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
namespace TopazKv.Features.KeyViewer.Layout;
internal sealed class KvHistory(int maxDepth = KvHistory.DefaultDepth) {
    internal const int DefaultDepth = 50;
    internal const float NudgeCoalesceSeconds = 0.5f;
    private readonly List<string> past = [];
    private readonly List<string> future = [];
    private readonly int depth = Math.Max(1, maxDepth);
    private float lastNudgeAt = float.NegativeInfinity;
    internal bool CanUndo => past.Count > 0;
    internal bool CanRedo => future.Count > 0;
    internal int UndoDepth => past.Count;
    // Fires per recorded step (coalesced nudges count once), so the editor can mirror it onto a shared timeline.
    internal Action Pushed { get; set; }
    internal void Push(string snapshot) {
        if(snapshot == null || (past.Count > 0 && past[^1] == snapshot)) return;
        past.Add(snapshot);
        if(past.Count > depth) past.RemoveAt(0);
        future.Clear();
        Pushed?.Invoke();
    }
    internal void PushNudge(string snapshot, float now) {
        if(now - lastNudgeAt <= NudgeCoalesceSeconds) return;
        lastNudgeAt = now;
        Push(snapshot);
    }
    internal void EndNudge() => lastNudgeAt = float.NegativeInfinity;
    internal string Undo(string current) {
        // A press that moved nothing still pushed; drop those so one Ctrl+Z always changes something.
        while(past.Count > 0 && past[^1] == current) past.RemoveAt(past.Count - 1);
        if(past.Count == 0) return null;
        string snapshot = past[^1];
        past.RemoveAt(past.Count - 1);
        if(current != null) future.Add(current);
        return snapshot;
    }
    internal string Redo(string current) {
        if(future.Count == 0) return null;
        string snapshot = future[^1];
        future.RemoveAt(future.Count - 1);
        if(current != null) past.Add(current);
        return snapshot;
    }
    internal void Clear() {
        past.Clear();
        future.Clear();
        EndNudge();
    }
}
