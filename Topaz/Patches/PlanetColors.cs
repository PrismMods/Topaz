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
}
