#if DEBUG
using System.Collections;
using UnityEngine;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // Custom planet colours reach the game's own colour lookup and the planets on screen, and leave when switched off.
        private static IEnumerator PlanetColorsTest()
        {
            var s = MainClass.Settings;
            s.PlanetColorsEnabled = false;
            Color own = Persistence.GetPlayerColor(true).ToRealColor();

            var fire = new Color(0.1f, 0.9f, 0.3f, 1f);
            s.PlanetFireColor = new KvColor { R = fire.r, G = fire.g, B = fire.b, A = 1f };
            s.PlanetColorsEnabled = true;
            Check("planet-colors.lookup", Near(Persistence.GetPlayerColor(true).ToRealColor(), fire));

            PlanetColors.Refresh();
            yield return null;
            PlanetarySystem system = Object.FindFirstObjectByType<PlanetarySystem>();
            Check("planet-colors.system", system != null && system.planetRed != null);
            if (system != null && system.planetRed != null)
            {
                Color shown = system.planetRed.planetRenderer.GetPlanetColor();
                Check("planet-colors.on-planet", Near(shown, fire), shown.ToString());
                s.PlanetColorsEnabled = false;
                PlanetColors.Refresh();
                yield return null;
                Check("planet-colors.off", Near(Persistence.GetPlayerColor(true).ToRealColor(), own)
                    && !Near(system.planetRed.planetRenderer.GetPlanetColor(), fire));
            }
            s.PlanetColorsEnabled = false;
            PlanetColors.Refresh();
        }

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
    }
}
#endif
