// Mirrored from Quartz (GPL-3.0), Quartz/Plugins/PluginIdentityResolver.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using TopazKv.Core;
namespace TopazKv.Plugins;
public static class PluginIdentityResolver {
    private static ResolveEventHandler handler;
    private static int refCount;
    private static readonly Dictionary<string, Assembly> current = new(StringComparer.Ordinal);
    public static void Publish(Assembly assembly) {
        if(assembly == null) return;
        try {
            string name = assembly.GetName().Name;
            if(!string.IsNullOrEmpty(name)) current[name] = assembly;
        } catch(Exception e) { Diag.Ignore(e); }
    }
    public static void Withdraw(Assembly assembly) {
        if(assembly == null) return;
        try {
            string name = assembly.GetName().Name;
            if(string.IsNullOrEmpty(name)) return;
            if(current.TryGetValue(name, out Assembly held) && ReferenceEquals(held, assembly)) current.Remove(name);
        } catch(Exception e) { Diag.Ignore(e); }
    }
    public static void Hook() {
        if(refCount++ > 0) return;
        Assembly mod = typeof(PluginIdentityResolver).Assembly;
        handler = (_, args) => {
            string name = new AssemblyName(args.Name).Name;
            // Every core answers to "Quartz" so one .qaddon loads under all builds.
            if(name is "Quartz" or "QuartzUmm" or "QuartzKeyViewer" or "QuartzKeyViewerUmm") return mod;
            if(name == null) return null;
            if(current.TryGetValue(name, out Assembly live)) return live;
            // Old per-feature module assemblies map to the core; type names are unchanged.
            return name.StartsWith("Quartz.Module.", StringComparison.Ordinal) ? mod : null;
        };
        AppDomain.CurrentDomain.AssemblyResolve += handler;
    }
    public static void Unhook() {
        if(refCount == 0 || --refCount > 0) return;
        if(handler == null) return;
        AppDomain.CurrentDomain.AssemblyResolve -= handler;
        handler = null;
        current.Clear();
    }
}
