using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Topaz
{
    // Throttles AudioSource.GetSpectrumData (an expensive native FFT) to every other
    // frame, halving the cost left after scrConductor's getSpectrum && !lofiVersion gate.
    [HarmonyPatch(typeof(scrConductor), "Update")]
    internal static class ConductorSpectrumThrottlePatch
    {
        private static int _frame;
        private static bool _suppressed;

        public static void Prefix(scrConductor __instance)
        {
            _suppressed = false;
            if (__instance.getSpectrum && MainClass.Settings.OptimizationsEnabled
                && MainClass.Settings.OptSpectrumThrottle && ++_frame % 2 != 0)
            {
                __instance.getSpectrum = false;
                _suppressed = true;
            }
        }

        public static void Postfix(scrConductor __instance)
        {
            if (_suppressed)
                __instance.getSpectrum = true;
        }
    }

    // After loading a custom-level texture from disk, optionally compresses to DXT and
    // calls Apply(false, true) to release the CPU-side pixel copy once on the GPU.
    // 3.x does the release itself, so this and its two settings are for 2.x only.
    [HarmonyPatch(typeof(TextureManager), "LoadTexture")]
    internal static class TextureManagerLoadTexturePatch
    {
        private static bool Prepare() => !GameCompat.CoopEra;

        public static void Postfix(ref Texture2D __result)
        {
            if (!MainClass.Settings.OptimizationsEnabled || !MainClass.Settings.OptTextureNonReadable) return;
            if (__result == null || !__result.isReadable) return;
            if (MainClass.Settings.OptTextureDXT && __result.width % 4 == 0 && __result.height % 4 == 0)
                __result.Compress(false);
            __result.Apply(false, true);
        }
    }

    // Quartz optimizer port (FastBloomPatch): skip VideoBloom's extra downsample/blur passes
    // for the duration of the render, restoring the game-owned flag unconditionally after.
    [HarmonyPatch(typeof(VideoBloom), "OnRenderImage")]
    internal static class FastBloomPatch
    {
        public static void Prefix(VideoBloom __instance, out bool __state)
        {
            __state = __instance.HighQuality;
            if (MainClass.Settings.OptimizationsEnabled && MainClass.Settings.OptFastBloom)
                __instance.HighQuality = false;
        }

        public static void Postfix(VideoBloom __instance, bool __state) => __instance.HighQuality = __state;
    }

    // Quartz optimizer port (NoOpScreenTile/ScrollPatch): these full-screen effects run their
    // shader pass even when configured to do nothing (1x1 tiling, zero scroll offset AND speed);
    // a plain Blit is identical output for one less pass. Thresholds match Quartz exactly.
    [HarmonyPatch(typeof(ScreenTile), "OnRenderImage")]
    internal static class ScreenTileNoOpPatch
    {
        public static bool Prefix(ScreenTile __instance, RenderTexture sourceTexture, RenderTexture destTexture)
        {
            if (!MainClass.Settings.OptimizationsEnabled || !MainClass.Settings.OptSkipNoOpScreenFilters)
                return true;
            if (!IsOne(__instance.tileX) || !IsOne(__instance.tileY)) return true;
            Graphics.Blit(sourceTexture, destTexture);
            return false;
        }

        internal static bool IsOne(float v) => Mathf.Abs(v - 1f) <= 0.0001f;
    }

    [HarmonyPatch(typeof(ScreenScroll), "OnRenderImage")]
    internal static class ScreenScrollNoOpPatch
    {
        public static bool Prefix(ScreenScroll __instance, RenderTexture sourceTexture, RenderTexture destTexture)
        {
            if (!MainClass.Settings.OptimizationsEnabled || !MainClass.Settings.OptSkipNoOpScreenFilters)
                return true;
            if (!IsZero(__instance.scrollOffset) || !IsZero(__instance.scrollSpeed)) return true;
            Graphics.Blit(sourceTexture, destTexture);
            return false;
        }

        private static bool IsZero(Vector2 v) => v.sqrMagnitude <= 1e-08f;
    }

    // scrPlanet.Update's per-frame Physics2D.OverlapCircleAll allocates a Collider2D[]
    // each time. Use OverlapCircleNonAlloc into a static buffer, returning Array.Empty on
    // the common zero-hit case, to eliminate the per-frame allocation.
    [HarmonyPatch(typeof(scrPlanet), "Update")]
    internal static class PlanetCollisionNonAllocPatch
    {
        private static readonly Collider2D[] _buf = new Collider2D[32];

        private static readonly MethodInfo _overlapAll =
            typeof(Physics2D).GetMethod("OverlapCircleAll", new[] { typeof(Vector2), typeof(float) });
        private static readonly MethodInfo _replacement =
            typeof(PlanetCollisionNonAllocPatch).GetMethod(nameof(OverlapDecorCircle));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instr in instructions)
            {
                if (instr.opcode == OpCodes.Call && (MethodInfo)instr.operand == _overlapAll)
                    yield return new CodeInstruction(OpCodes.Call, _replacement);
                else
                    yield return instr;
            }
        }

        public static Collider2D[] OverlapDecorCircle(Vector2 pos, float radius)
        {
            if (!MainClass.Settings.OptimizationsEnabled || !MainClass.Settings.OptPhysicsNonAlloc)
                return Physics2D.OverlapCircleAll(pos, radius);
            // Replicates the 2-arg OverlapCircleAll defaults (DefaultRaycastLayers, live
            // queriesHitTriggers, no depth bound) so the non-alloc query returns identical
            // hits. Built per call to track queriesHitTriggers; it's a stack struct, no alloc.
            var filter = new ContactFilter2D
            {
                useTriggers = Physics2D.queriesHitTriggers,
                useLayerMask = true,
                layerMask = Physics2D.DefaultRaycastLayers,
            };
            int count = Physics2D.OverlapCircle(pos, radius, filter, _buf);
            if (count == 0) return Array.Empty<Collider2D>();
            var result = new Collider2D[count];
            Array.Copy(_buf, result, count);
            return result;
        }
    }

    // scrFloor.Update (Volume color type) calls DOTween.Sequence() every frame before
    // checking specialColorPulse, abandoning it when == None (one wasted alloc per tile
    // per frame). The transpiler swaps in a wrapper returning a persistent no-op sequence
    // for the None case.
    [HarmonyPatch(typeof(scrFloor), "Update")]
    internal static class FloorVolumeTrackDOTweenPatch
    {
        private static Sequence _noop;

        private static readonly MethodInfo _seqMethod =
            typeof(DOTween).GetMethod("Sequence", Type.EmptyTypes);
        private static readonly MethodInfo _wrapper =
            typeof(FloorVolumeTrackDOTweenPatch).GetMethod(nameof(SequenceOrNoop));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instr in instructions)
            {
                if (instr.opcode == OpCodes.Call && (MethodInfo)instr.operand == _seqMethod)
                {
                    // Stack before: (empty) — DOTween.Sequence() takes no args.
                    // Stack after our replacement: push this, call SequenceOrNoop(scrFloor) → Sequence.
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, _wrapper);
                }
                else
                {
                    yield return instr;
                }
            }
        }

        public static Sequence SequenceOrNoop(scrFloor floor)
        {
            if (!MainClass.Settings.OptimizationsEnabled || !MainClass.Settings.OptVolumeTrackDOTween)
                return DOTween.Sequence();
            if (floor.specialColorPulse == TrackColorPulse.None)
            {
                // Return a persistent paused sequence; the None branch never uses it.
                if (_noop == null || !_noop.active)
                    _noop = DOTween.Sequence().SetAutoKill(false).Pause();
                return _noop;
            }
            return DOTween.Sequence();
        }
    }

    /* Level select's news sign pulses its text colour with an endless DOColor tween once the news
       has a link. Every TMP_Text.color write marks the label dirty, so TMP rebuilt the whole text
       each frame (0.75 ms at 120 fps) for as long as the scene stayed open. The pulse now writes
       the mesh's vertex colours directly, which is all that rebuild changed. */
    [HarmonyPatch]
    internal static class NewsSignPulsePatch
    {
        // By name: older games have no news sign, and an older TMP may name its fields differently.
        private static readonly Type _sign = typeof(scrController).Assembly.GetType("NewsSign");
        private static readonly FieldInfo _fontColor = AccessTools.Field(typeof(TMP_Text), "m_fontColor");
        private static readonly FieldInfo _linear = AccessTools.Field(typeof(TMP_Text), "m_ConvertToLinearSpace");
        private static AccessTools.FieldRef<TMP_Text, Color> _color;

        private static bool Prepare() => _sign != null && _fontColor != null && AccessTools.Method(_sign, "ShowNews") != null;
        private static MethodBase TargetMethod() => AccessTools.Method(_sign, "ShowNews");

        public static void Postfix(TMP_Text ___text, Tween ___clickableTween)
        {
            if (!MainClass.Settings.OptimizationsEnabled || ___text == null) return;
            if (!(___clickableTween is TweenerCore<Color, Color, ColorOptions> pulse)) return;
            // A linear-space label converts its mesh colours; leave that case to the game.
            if (_linear != null && (bool)_linear.GetValue(___text)) return;
            if (_color == null) _color = AccessTools.FieldRefAccess<TMP_Text, Color>(_fontColor);
            TMP_Text text = ___text;
            pulse.setter = c => SetColor(text, c);
        }

        private static void SetColor(TMP_Text t, Color c)
        {
            if (t == null) return;
            TMP_TextInfo info = t.textInfo;
            /* Whatever a plain copy would get wrong goes the game's way: a rebuild already pending,
               a hidden label, a gradient, or rich text (a <color> tag owns its characters' colour). */
            if (info == null || t.havePropertiesChanged || !t.IsActive() || t.enableVertexGradient
                || (t.richText && t.text.IndexOf('<') >= 0))
            {
                t.color = c;
                return;
            }
            ref Color current = ref _color(t);
            c.a = current.a;   // NewsSign.Update sets text.alpha every frame; the alpha stays its own
            Color32 from = current, to = c;
            current = c;
#if DEBUG
            Count(t);
#endif
            if (from.r == to.r && from.g == to.g && from.b == to.b) return;
            TMP_CharacterInfo[] chars = info.characterInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                if (!chars[i].isVisible) continue;
                Color32[] colors = info.meshInfo[chars[i].materialReferenceIndex].colors32;
                int v = chars[i].vertexIndex;
                if (colors == null || v + 3 >= colors.Length) continue;
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = to;
            }
            t.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

#if DEBUG
        // Debug builds log, three times per label, whether the pulse still rebuilds it. The first count
    // includes the sign fading in; "0 text rebuilds" after that passes.
        private static TMP_Text _watched;
        private static bool _hooked;
        private static int _steps, _rebuilds;

        private static void Count(TMP_Text t)
        {
            if (!_hooked)
            {
                _hooked = true;
                TMPro_EventManager.TEXT_CHANGED_EVENT.Add(o => { if (ReferenceEquals(o, _watched)) _rebuilds++; });
            }
            if (!ReferenceEquals(_watched, t)) { _watched = t; _steps = _rebuilds = 0; }
            if (++_steps % 600 == 0 && _steps <= 1800)
            {
                TopazLog.Log("[news] pulse: 600 colour steps, " + _rebuilds + " text rebuilds");
                _rebuilds = 0;
            }
        }
#endif
    }
}
