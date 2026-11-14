// Mirrored from Quartz (GPL-3.0), Quartz/IO/Interface/ISettingsFile.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
namespace TopazKv.IO.Interface;
public interface ISettingsFile {
    JToken Serialize();
    void Deserialize(JToken token);
}
