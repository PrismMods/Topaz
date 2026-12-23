using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Topaz
{
    /* Tweaks tab: the fire and ice planets in any colour. Everything in the game that shows a
       player's colour (planets, tails, the title logo, the pause menu's planets) asks
       Persistence.GetPlayerColor, so answering there covers all of it and leaves the save alone.
       A game too old to have PlanetColor fails to bind this class, and the resilient patcher skips it. */
    [HarmonyPatch(typeof(Persistence), "GetPlayerColor")]
    internal static class PlanetColors
    {
        public static void Postfix(bool __0, ref PlanetColor __result)
        {
            var s = MainClass.Settings;
            if (s == null || !s.PlanetColorsEnabled || !MainClass.FeaturesOn) return;
            KvColor c = __0 ? s.PlanetFireColor : s.PlanetIceColor;
            if (c != null) __result = new PlanetColor(new Color(c.R, c.G, c.B, 1f));
        }

        /// Puts the colours on the planets already in the scene, after the setting changes.
        internal static void Refresh()
        {
            try { Reload(); }
            catch (Exception e) { TopazLog.Debug("PlanetColors: refresh failed: " + e.Message); }
        }

        // Apart and not inlined: on a game without these types the failure stays inside Refresh's try.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Reload()
        {
            if (scrController.coopMode) return;   // co-op paints each player's planets its own way
            foreach (var system in UnityEngine.Object.FindObjectsByType<PlanetarySystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                system.LoadPlanetColors(0);
        }
    }

    /* The tail and the ring in colours of their own. The game paints both from the planet's colour
       whenever it loads one (PlanetRenderer.LoadPlanetColor), so they are repainted right after;
       with the option off that load alone puts them back. */
    [HarmonyPatch(typeof(PlanetRenderer), "LoadPlanetColor")]
    internal static class PlanetPartColors
    {
        public static void Postfix(PlanetRenderer __instance, bool __0)
        {
            var s = MainClass.Settings;
            if (s == null || !s.PlanetColorsEnabled || !s.PlanetPartColors || !MainClass.FeaturesOn) return;
            if (__instance.objectDecoration != null) return;   // a planet-shaped decoration keeps the level's colours
            KvColor tail = __0 ? s.PlanetFireTailColor : s.PlanetIceTailColor;
            KvColor ring = __0 ? s.PlanetFireRingColor : s.PlanetIceRingColor;
            if (tail != null) __instance.SetTailColor(new Color(tail.R, tail.G, tail.B, 1f));
            // As the game's own SetRingColor (private) does: the colour at 40% alpha.
            if (ring != null && __instance.ringComp != null) __instance.ringComp.color = new Color(ring.R, ring.G, ring.B, 0.4f);
        }
    }
}
