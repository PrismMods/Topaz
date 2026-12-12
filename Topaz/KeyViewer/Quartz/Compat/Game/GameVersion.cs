// Mirrored from Quartz (GPL-3.0), Quartz/Compat/Game/GameVersion.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.Reflection;
using TopazKv.Core;
namespace TopazKv.Compat.Game;
public static class GameVersion {
    private static bool? legacy;
    private static bool resolved;
    private static int release;
    public static int Release {
        get {
            if(!resolved) Resolve();
            return release;
        }
    }
    public static bool IsLegacy => legacy ??= Refl.Type("scrMarginTracker") == null;
    public static string DisplayRelease => Release == 0 ? "r?" : "r" + Release;
    private static void Resolve() {
        resolved = true;
        try {
            Assembly game = typeof(ADOBase).Assembly;
            foreach(string holder in new[] { "Releases", "GCNS" }) {
                FieldInfo f = game.GetType(holder)?.GetField(
                    "releaseNumber", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if(f == null) continue;
                object raw = f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(null);
                if(raw is not int i) continue;
                release = i;
                return;
            }
        } catch(Exception e) {
            Diag.Ignore(e);
            release = 0;
        }
    }
}
