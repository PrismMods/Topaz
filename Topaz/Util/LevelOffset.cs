using System;
using HarmonyLib;

namespace Topaz
{
    /* The two offsets a suggestion can go to. The game's input offset (its settings menu's value,
       kept per audio device) moves every level. A level's own correction is kept by Topaz under the
       level's key and added to scrConductor.addoffset, the song offset, each time its music starts;
       the level file is never written.

       Units: the input offset is in real ms, the song offset in song ms, so a correction measured
       in real ms is multiplied by the pitch on its way into the song offset. */
    internal static class LevelOffset
    {
        private static string _key;           // the level whose music started last
        private static double _inForce;       // song ms its song offset carries now
        private static scrConductor _on;      // and what that offset was without it
        private static double _base, _shifted;

        internal static bool HasLevel => _key != null;

        // The property, not the preset's field: Quartz's fractional offset answers through it.
        internal static float InputMs => scrConductor.calibration_i * 1000f;
        internal static string Device => scrConductor.currentPreset.outputName;
        internal static double LevelMs => AttemptsStore.GetOffsetMs(_key);

        // Saved for this level but not heard yet: it starts with the next attempt. Real ms.
        internal static float PendingMs => (float)((LevelMs - _inForce) / Pitch);

        internal static double Pitch
        {
            get
            {
                var c = scrConductor.instance;
                return c != null && c.song != null && c.song.pitch > 0f ? c.song.pitch : 1.0;
            }
        }

        // What the game's own settings menu does, then its save file.
        internal static void SetInput(int ms)
        {
            scrConductor.currentPreset.inputOffset = ms;
            scrConductor.SaveCurrentPreset();
            Persistence.WriteSaveToDisk();
            TopazLog.Log("[offset] input offset set to " + ms + " ms for " + Device);
        }

        // The level on screen: the menu can ask before its first key press, which starts the music.
        internal static void SetLevel(double songMs)
        {
            string key = CurrentKey() ?? _key;
            if (key == null) return;
            AttemptsStore.SetOffsetMs(key, songMs);
            TopazLog.Log("[offset] song offset correction " + songMs.ToString("0.0") + " ms for " + key);
        }

        // Everything that moves the hits, in force or saved for the next attempt. Real ms.
        internal static double TotalMs => InputMs + LevelMs / Pitch;

        // Null outside a level.
        internal static string CurrentKey()
        {
            var c = scrController.instance;
            return c != null && c.gameworld ? LevelKey.Resolve().Key : null;
        }

        internal static void OnMusicStart(scrConductor c)
        {
            _key = CurrentKey();
            // A retry can keep the offset we already moved; a level load writes the level's own back.
            _base = ReferenceEquals(c, _on) && c.addoffset == _shifted ? _base : c.addoffset;
            _on = c;
            _inForce = LevelMs;
            c.addoffset = _shifted = _base + _inForce / 1000.0;
        }

        /* Before the music is scheduled: the count-in, the hit sounds and the tiles are all timed
           from addoffset, so moving it any later would split them. */
        [HarmonyPatch(typeof(scrConductor), "StartMusic")]
        private static class StartMusicPatch
        {
            public static void Prefix(scrConductor __instance)
            {
                try { OnMusicStart(__instance); }
                catch (Exception e) { TopazLog.Log("[offset] not applied: " + e.Message); }
            }
        }
    }
}
