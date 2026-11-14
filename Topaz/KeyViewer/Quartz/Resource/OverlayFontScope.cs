// Mirrored from Quartz (GPL-3.0), Quartz/Resource/OverlayFontScope.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace TopazKv.Resource;
// Marks an overlay's texts (or a settings-window preview of them) so they take that overlay's font, not the menu font.
internal sealed class OverlayFontScope : MonoBehaviour {
    // FontManager.For key; null follows the global font.
    public string Key;
}
