using UnityEngine;

namespace Topaz.UI.Menu
{
    /* The rail's pictograms, drawn in code since Topaz ships no images: rounded boxes
       and rings on a 16-unit grid, white, tinted by whoever shows them. */
    internal static class Icons
    {
        private struct Shape { public float X, Y, W, H, R, Line; }   // Line > 0: an outline that wide

        private static Shape Box(float x, float y, float w, float h, float r = 1f, float line = 0f)
            => new Shape { X = x, Y = y, W = w, H = h, R = r, Line = line };

        // A line with round ends between two points: W and H hold the second, a negative Line marks it.
        private static Shape Stroke(float x, float y, float x2, float y2, float r = .7f)
            => new Shape { X = x, Y = y, W = x2, H = y2, R = r, Line = -1f };

        // A wheel with a hole and eight teeth.
        private static Shape[] Gear()
        {
            var s = new Shape[9];
            s[0] = Box(2.8f, 2.8f, 10.4f, 10.4f, 5.2f, 2.5f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, x = Mathf.Cos(a), y = Mathf.Sin(a);
                s[i + 1] = Stroke(8f + 4.6f * x, 8f + 4.6f * y, 8f + 6.2f * x, 8f + 6.2f * y, 1.1f);
            }
            return s;
        }

        // An arrow to the left over a line that turns back under it: undo. The other way round: redo.
        private static Shape[] Turn(bool redo)
        {
            var at = new Vector2[11];
            at[0] = new Vector2(2f, 5.6f);
            for (int i = 0; i <= 8; i++)
            {
                float a = (i / 8f - .5f) * Mathf.PI;
                at[i + 1] = new Vector2(10.2f + 3.6f * Mathf.Cos(a), 9.2f + 3.6f * Mathf.Sin(a));
            }
            at[10] = new Vector2(6.8f, 12.8f);
            var s = new Shape[12];
            for (int i = 0; i < 10; i++) s[i] = Stroke(at[i].x, at[i].y, at[i + 1].x, at[i + 1].y);
            s[10] = Stroke(5.2f, 2.4f, 2f, 5.6f);
            s[11] = Stroke(5.2f, 8.8f, 2f, 5.6f);
            if (redo) for (int i = 0; i < s.Length; i++) { s[i].X = 16f - s[i].X; s[i].W = 16f - s[i].W; }
            return s;
        }

        internal static readonly Texture2D
            Undo = Make(Turn(false)), Redo = Make(Turn(true)),
            Overlay = Make(Box(1, 2, 14, 12, 2, 1.5f), Box(4, 5, 5, 1.5f, .7f), Box(4, 8, 8, 1.5f, .7f)),
            Keys = Make(Box(1, 2, 6, 6, 1.5f, 1.5f), Box(9, 2, 6, 6, 1.5f, 1.5f), Box(1, 10, 14, 4, 1.5f, 1.5f)),
            Input = Make(Box(1, 3, 14, 10, 2, 1.5f), Box(4, 6, 1.6f, 1.6f, .4f), Box(7.2f, 6, 1.6f, 1.6f, .4f), Box(10.4f, 6, 1.6f, 1.6f, .4f), Box(5, 9, 6, 1.5f, .7f)),
            Game = Make(Box(1, 1, 6, 6, 1.5f, 1.5f), Box(9, 1, 6, 6, 1.5f, 1.5f), Box(1, 9, 6, 6, 1.5f, 1.5f), Box(9, 9, 6, 6, 1.5f)),
            Prefs = Make(Gear()),
            Misc = Make(Box(1, 6.5f, 3, 3, 1.5f), Box(6.5f, 6.5f, 3, 3, 1.5f), Box(12, 6.5f, 3, 3, 1.5f)),
            Updates = Make(Stroke(8, 1.8f, 8, 10.2f), Stroke(4.6f, 6.8f, 8, 10.2f), Stroke(11.4f, 6.8f, 8, 10.2f), Stroke(2.2f, 14, 13.8f, 14)),
            Sliders = Make(Box(1, 3.3f, 14, 1.5f, .7f), Box(4, 2, 4, 4, 2), Box(1, 11.3f, 14, 1.5f, .7f), Box(9, 10, 4, 4, 2)),
            Move = Make(Stroke(8, 1.5f, 8, 14.5f), Stroke(1.5f, 8, 14.5f, 8),
                        Stroke(6, 3.5f, 8, 1.5f), Stroke(10, 3.5f, 8, 1.5f), Stroke(6, 12.5f, 8, 14.5f), Stroke(10, 12.5f, 8, 14.5f),
                        Stroke(3.5f, 6, 1.5f, 8), Stroke(3.5f, 10, 1.5f, 8), Stroke(12.5f, 6, 14.5f, 8), Stroke(12.5f, 10, 14.5f, 8));

        private static Texture2D Make(params Shape[] shapes)
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = float.MaxValue;
                    // Row 0 of a texture is its bottom.
                    foreach (var s in shapes) d = Mathf.Min(d, Distance(s, (x + .5f) / 4f, 16f - (y + .5f) / 4f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(.5f - d * 4f) * 255f));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        private static float Distance(Shape s, float x, float y)
        {
            if (s.Line < 0f)
            {
                Vector2 a = new Vector2(s.X, s.Y), ab = new Vector2(s.W, s.H) - a, ap = new Vector2(x, y) - a;
                return (ap - ab * Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude)).magnitude - s.R;
            }
            float qx = Mathf.Abs(x - s.X - s.W / 2f) - s.W / 2f + s.R, qy = Mathf.Abs(y - s.Y - s.H / 2f) - s.H / 2f + s.R;
            float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - s.R;
            return s.Line > 0f ? Mathf.Abs(d + s.Line / 2f) - s.Line / 2f : d;
        }
    }
}
