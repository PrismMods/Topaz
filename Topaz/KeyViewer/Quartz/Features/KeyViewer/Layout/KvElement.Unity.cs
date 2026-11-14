// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/Layout/KvElement.Unity.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace TopazKv.Features.KeyViewer.Layout;
internal sealed partial class KvElement {
    internal KeyCode KeyCodeValue => KeyViewerOverlay.ResolveGlobalKey(GlobalKey);
    internal KeyCode GhostKeyCodeValue => KeyViewerOverlay.ResolveGlobalKey(GhostKey);
    internal Rect Bounds => new(X, Y, W, H);
    internal void BindKey(KeyCode key) => GlobalKey = KvKeyNames.ToGlobalKeyOrRaw(key);
    internal void BindGhostKey(KeyCode key) =>
        GhostKey = key == KeyCode.None ? "" : KvKeyNames.ToGlobalKeyOrRaw(key);
}
