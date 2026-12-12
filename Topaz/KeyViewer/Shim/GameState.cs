using System;
using TopazKv.Core;
using UnityEngine;

namespace TopazKv.Game.Stats
{
    // The level reads the key viewer makes, from the game's own singletons.
    internal static class GameStats
    {
#if DEBUG
        internal static bool ForceInGame { get; set; }
#endif

        // Playing a level (not paused, not editing in the editor).
        internal static bool InGame
        {
            get
            {
#if DEBUG
                if (ForceInGame) return true;
#endif
                try
                {
                    scrController c = scrController.instance;
                    if (c == null || !c.gameworld || c.paused) return false;
                    if (ADOBase.isLevelEditor && scnEditor.instance != null && scnEditor.instance.inStrictlyEditingMode) return false;
                    return true;
                }
                catch (Exception e) { Diag.Ignore(e); return false; }
            }
        }

        internal static bool RunCleared
        {
            get
            {
                try { return scrController.instance != null && scrController.instance.state == States.Won; }
                catch (Exception e) { Diag.Ignore(e); return false; }
            }
        }

        internal static float Progress
        {
            get
            {
                try
                {
                    scrController c = scrController.instance;
                    return c == null || c.currentSeqID == 0 ? 0f : c.percentComplete;
                }
                catch (Exception e) { Diag.Ignore(e); return 0f; }
            }
        }

        internal static float MapTimeSeconds
        {
            get
            {
                try { return scrConductor.instance == null ? 0f : Mathf.Max(0f, (float)scrConductor.instance.songposition_minusi); }
                catch (Exception e) { Diag.Ignore(e); return 0f; }
            }
        }

        // Chart length: the last floor's entry time.
        internal static float MapTotalTimeSeconds
        {
            get
            {
                var floors = Floors();
                return floors == null || floors.Count == 0 || floors[floors.Count - 1] == null ? 0f : (float)floors[floors.Count - 1].entryTime;
            }
        }

        internal static int MapFloorCount => Floors()?.Count ?? 0;

        internal static float MapTimeAtProgress(float ratio)
        {
            var floors = Floors();
            if (floors == null || floors.Count == 0) return -1f;
            int index = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(ratio) * floors.Count) - 1, 0, floors.Count - 1);
            return floors[index] != null ? (float)floors[index].entryTime : -1f;
        }

        private static System.Collections.Generic.List<scrFloor> Floors()
        {
            try { return scrLevelMaker.instance?.listFloors; }
            catch (Exception e) { Diag.Ignore(e); return null; }
        }
    }
}

namespace TopazKv.UI
{
    internal static class UICore
    {
        internal static bool MenuShowing => Topaz.PrismBridge.MenuShowing;
        internal static bool IsArranging => Topaz.UI.LocationEditor.IsActive;
        internal static bool IsReorganizing => false;
    }
}
