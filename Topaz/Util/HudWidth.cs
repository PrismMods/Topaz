using System;

namespace Topaz
{
    /* The game's HUD canvas is always 1000 units tall, so its width follows the window's shape: 1600
       at 16:10, 1778 at 16:9. An element that hangs from the left edge keeps its distance to that
       edge, so an offset that centres it in one shape does not in another. */
    internal static class HudWidth
    {
        /* The offset that keeps an element at the same share of a canvas `now` wide. centre: the middle
           of its place in the game, from the left edge. width: the canvas `off` was made for, and `now`
           afterwards; below 0 when just made, 0 when saved before this was kept. */
        internal static float Refit(float off, float centre, ref float width, float now)
        {
            // An old offset that meets the middle at 16:10 was made there (Topaz's default is one);
            // any other was made for the window it is used in.
            if (width == 0f && Math.Abs(centre + off - 800f) < 40f) width = 1600f;
            float was = width;
            width = now;
            return was <= 0f || off == 0f || Math.Abs(now - was) < 0.5f ? off : (centre + off) * now / was - centre;
        }
    }
}
