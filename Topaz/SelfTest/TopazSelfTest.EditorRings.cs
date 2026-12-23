#if DEBUG
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // Orbit rings in the level editor: drawn in a play-test, gone again after it, and off under the setting.
        private static IEnumerator EditorRings()
        {
            MainClass.Settings.HidePlanetRings = false;
            SceneManager.LoadScene("scnEditor");
            for (int i = 0; i < 180; i++) yield return null;
            var ed = ADOBase.editor;
            Check("editor-rings.editor", ed != null);
            if (ed == null) yield break;

            ed.Play();
            for (int i = 0; i < 240; i++) yield return null;
            Check("editor-rings.shown-in-play", DrawnRings() > 0);

            // The game turns the ring off itself here; a per-frame line.enabled write used to undo that.
            ed.SwitchToEditMode(false);
            for (int i = 0; i < 120; i++) yield return null;
            Check("editor-rings.gone-after-play", DrawnRings() == 0, DrawnRings() + " drawn");

            ed.Play();
            for (int i = 0; i < 120; i++) yield return null;
            MainClass.Settings.HidePlanetRings = true;
            for (int i = 0; i < 5; i++) yield return null;
            Check("editor-rings.setting-hides", DrawnRings() == 0, DrawnRings() + " drawn");
            ed.SwitchToEditMode(false);
            for (int i = 0; i < 30; i++) yield return null;
        }

        // Rings a camera would draw: line on, not forced off, and grown from the zero size they rest at.
        private static int DrawnRings()
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<scrRing>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var line = GameCompat.RingLine(r);
                if (line != null && line.enabled && !line.forceRenderingOff && r.transform.lossyScale.x > 0.01f) n++;
            }
            return n;
        }
    }
}
#endif
