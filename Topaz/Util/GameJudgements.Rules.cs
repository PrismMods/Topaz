using System;

namespace Topaz
{
    // The part that runs without the game (Topaz.Tests).
    internal static partial class GameJudgements
    {
        // The game stores steps of 0.25 from 0.5x (0) to 4x (14); 2 is 1x.
        internal const float MinScale = 0.5f, MaxScale = 4f, ScaleStep = 0.25f;

        internal static int ScaleSteps(float scale)
            => (int)Math.Round((Math.Max(MinScale, Math.Min(MaxScale, scale)) - MinScale) / ScaleStep);

        /* Topaz hid each kind on its own; the game's presets widen from XPerfect outward. The widest preset
           that hides nothing the player still saw; Topaz goes on hiding the kinds it leaves out. */
        internal static int PresetFor(bool all, bool xPerfect, bool perfect, bool elPerfect, bool earlyLate)
            => all ? 5 : !xPerfect ? 0 : !perfect ? 1 : !elPerfect ? 2 : !earlyLate ? 3 : 4;
    }
}
