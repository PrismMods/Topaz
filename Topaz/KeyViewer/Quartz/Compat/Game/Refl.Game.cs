// Mirrored from Quartz (GPL-3.0), Quartz/Compat/Game/Refl.Game.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System;
using HarmonyLib;
using TopazKv.Core;
namespace TopazKv.Compat.Game;
public static partial class Refl {
    internal sealed partial class Member {
        internal Func<TOwner, TValue> BindFieldGetter<TOwner, TValue>() where TOwner : class {
            if(fieldInfo == null || fieldInfo.IsStatic) return null;
            try {
                AccessTools.FieldRef<TOwner, TValue> field = AccessTools.FieldRefAccess<TOwner, TValue>(fieldInfo);
                return field == null ? null : o => o == null ? default : field(o);
            } catch(Exception e) {
                Diag.Ignore(e);
                return null;
            }
        }
        internal Func<TOwner, TValue> BindAnyGetter<TOwner, TValue>() where TOwner : class =>
            BindGetter<TOwner, TValue>() ?? BindFieldGetter<TOwner, TValue>();
    }
    public static Type Type(string name) {
        if(string.IsNullOrEmpty(name)) return null;
        try {
            return typeof(ADOBase).Assembly.GetType(name)
                ?? typeof(ADOBase).Assembly.GetType("ADOFAI." + name);
        } catch(Exception e) {
            Diag.Ignore(e);
            return null;
        }
    }
}
