// Mirrored from Quartz (GPL-3.0), Quartz/UI/Utility/EmptyGraphic.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
namespace TopazKv.UI.Utility;
public class EmptyGraphic : UnityEngine.UI.Graphic {
    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh) => vh.Clear();
}
