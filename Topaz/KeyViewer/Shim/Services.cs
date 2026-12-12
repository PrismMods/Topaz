using System;
using System.Collections.Generic;
using TMPro;
using TopazKv.Core;
using UnityEngine;

namespace TopazKv.Features
{
    internal static class FeatureService
    {
        // Topaz has no feature modules: the key limiter bridge stays unavailable and Topaz feeds its own limiter.
        internal static Handle Find(string id) => null;

        internal sealed class Handle
        {
            internal bool Loaded { get; set; }
        }
    }
}

namespace TopazKv.Features.KeyLimiter
{
    internal static class KeyLimiter
    {
        internal static KeyLimiterSettings Conf => null;
        internal static void EnsureConf() { }
        internal static void SetAllowedKeys(int[] keys) { }
    }

    internal sealed class KeyLimiterSettings
    {
        internal int[] AllowedKeys { get; set; }
    }
}

namespace TopazKv.Prism
{
    internal static class PrismBridge
    {
        // Topaz's own pollers set RawReadExempt around their reads; the shared gate covers the rest.
        internal static void Exempt(Action action)
        {
            bool was = Topaz.KeyLimiter.RawReadExempt;
            Topaz.KeyLimiter.RawReadExempt = true;
            try { PrismLib.UI.Toolkit.InputGate.Exempt(action); }
            finally { Topaz.KeyLimiter.RawReadExempt = was; }
        }
    }
}

namespace TopazKv.Resource
{
    internal static class FontManager
    {
        // The key viewer font and label weight from Topaz's settings; the game's font when none is installed.
        internal static TMP_FontAsset For(string overlayKey)
        {
            var fonts = Topaz.MainClass.AvailableFonts;
            var s = Topaz.MainClass.Settings;
            if (fonts.Count == 0 || s == null) return Topaz.GameFontApplier.GameFont;
            var entry = Topaz.FontLoader.Find(fonts, s.EffectiveKeyViewerFont) ?? Topaz.FontLoader.Find(fonts, s.FontName) ?? fonts[0];
            Topaz.FontLoader.SplitWeight(entry.Name, out string family, out _);
            return (Topaz.MainClass.FindFamilyWeight(family, s.KeyViewerLabelWeight) ?? entry).TmpFont;
        }

        internal static TMP_FontAsset GetFont(string name) =>
            Topaz.FontLoader.Find(Topaz.MainClass.AvailableFonts, name)?.TmpFont ?? For(null);

        internal static IReadOnlyList<string> GetAvailableFonts() =>
            Topaz.MainClass.AvailableFonts.ConvertAll(e => e.Name);
    }

    internal enum Asset
    {
        Tabub,
    }

    internal sealed class ResourceManager
    {
        private bool _logged;

        // Topaz ships none of Quartz's bundle images: features that need one hide.
        internal T Get<T>(Asset asset) where T : class
        {
            if (!_logged) { _logged = true; MainCore.Log.Msg(asset + " image is Quartz-only; hidden unless a custom image is set"); }
            return null;
        }
    }

    internal enum UISliceSprite
    {
        Circle256P1024 = 0,
    }

    // The procedural rounded shapes of Quartz's SpriteManager, scaled to the screen like Quartz's UI.
    // Adapted from Quartz (GPL-3.0), Resource/SpriteManager.cs; recheck it against that file on each mirror resync.
    internal sealed class SpriteManager
    {
        private const float CornerUnitsP1024 = 12f;
        private static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);
        private readonly Dictionary<object, Sprite> _cache = new Dictionary<object, Sprite>();

        internal Sprite Get(UISliceSprite sprite)
        {
            int r = CornerPixels(CornerUnitsP1024);
            return Cached(sprite, () => Sliced(ProceduralTexture.Circle(r), r, CornerUnitsP1024));
        }

        internal Sprite GetFilled(float cornerUnits)
        {
            int r = CornerPixels(cornerUnits);
            return Cached(("filled", cornerUnits), () => Sliced(ProceduralTexture.Circle(r), r, cornerUnits));
        }

        internal Sprite GetRing(float cornerUnits, float strokeUnits)
        {
            int r = CornerPixels(cornerUnits);
            int stroke = Mathf.Max(1, Mathf.RoundToInt(strokeUnits * PixelScale()));
            return Cached((cornerUnits, strokeUnits), () => Sliced(ProceduralTexture.CircleOutline(r, stroke), r, cornerUnits));
        }

        private Sprite Cached(object key, Func<Sprite> make)
        {
            if (!_cache.TryGetValue(key, out Sprite s) || s == null) _cache[key] = s = make();
            return s;
        }

        private static Sprite Sliced(Texture2D tex, int border, float cornerUnits) =>
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                border * 100f / cornerUnits, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        private static float PixelScale() =>
            Mathf.Sqrt(Screen.width / ReferenceResolution.x * (Screen.height / ReferenceResolution.y));

        private static int CornerPixels(float units) => Mathf.Max(2, Mathf.RoundToInt(units * PixelScale()));
    }
}

namespace TopazKv.UI.Generator
{
    internal static class GenerateUI
    {
        internal static string Tr(string key, string def) => KvText.Get(key, def);

        internal static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        // Quartz's settings-row builders; the mirror's anchor dropdowns are menu code Topaz never calls.
        internal static RectTransform Row(Transform parent, float height = 50f) => null;
        internal static void DropDown<T>(Transform parent, T defaultValue, T value, IReadOnlyList<T> values,
            Func<T, string> display, Action<T> onChanged, string id, float width = 0f, string leftLabel = null) { }
    }
}
