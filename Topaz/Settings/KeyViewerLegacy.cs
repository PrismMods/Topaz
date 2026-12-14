using System.Collections.Generic;

namespace Topaz
{
    // The row key viewer model, as Settings.xml stores it. Free of game types apart from
    // UnityEngine's Color and KeyCode, so the offline tests can link it.
    public class KvColor
    {
        public float R, G, B, A;
        public UnityEngine.Color ToColor() => new UnityEngine.Color(R, G, B, A);
    }

    public class KeyViewerCell
    {
        public string Token = "";    // "Tab" / "KPS" / "Total" / "A" / "[" / etc.
        public string Label = null;  // optional display override; null = auto from Token
        public float WidthMul = 1f;  // relative width within its row (default 1.0)
        // Per-key label size override in pt. 0 = use the preset's Label size.
        public int LabelSize = 0;
    }

    public class KeyViewerRow
    {
        public List<KeyViewerCell> Cells = new List<KeyViewerCell>();
        public float Height = 60f;
        public KvColor RainColor = null;
        // Set once the user picks a rain color for this row. Accent-as-theme leaves those
        // rows alone; without the flag it can't tell a chosen color from the factory blue.
        public bool RainColorCustom = false;
        /* Per-row rain width in px. 0 = derive from the preset's Width step by row depth,
           which is what shipped — and why Width step could never narrow the TOP row (depth 0).
           Set it per row to control the first row, or any row, independently. */
        public float RainWidth = 0f;
        public bool ShowRain = true;

        public void EnsureDefaults()
        {
            if (Cells == null) Cells = new List<KeyViewerCell>();
            foreach (var c in Cells) if (c.WidthMul <= 0f) c.WidthMul = 1f;
        }
    }

    public class KeyViewerPreset
    {
        public string Name              = "Preset";
        public bool   PersistCounts     = true;
        public List<KeyViewerRow> Rows  = null;
        public float  KeyWidth          = 60f;
        public int    Radius            = 8;
        public float  BorderWidth       = 0f;
        public KvColor BorderIdle       = null;
        public KvColor BorderHeld       = null;
        public float  Gap               = 4f;
        public float  X                 = 0.01f;
        public float  Y                 = 0.01f;
        public float  Scale             = 1.0f;
        public float  RainDistance      = 300f;
        public float  RainTrackLength    = 390f;
        public float  RainSpeed         = 500f;
        public float  RainWidthStep     = 14f;
        public float  RainShadowSize    = 0f;
        public float  RainGlowSize      = 0f;
        public int    RainRadius        = 0;
        public KvColor RainShadowColor  = null;
        // Multiplies the column color, so white = glow in the key's own color.
        public KvColor RainGlowColor    = null;
        public KvColor BgIdle           = null;
        public KvColor BgHeld           = null;
        public KvColor TxtIdle          = null;
        public KvColor TxtHeld          = null;
        public int     LabelSize        = 16;
        public bool    ShowLabel        = true;
        public KvColor CountIdle        = null;
        public KvColor CountHeld        = null;
        public int     CountSize        = 13;
        public bool    ShowCount        = true;
        public bool    ShowBackground   = true;
        public bool    ShowBorder       = true;
        public bool    ShowRain         = true;

        /* Effective cell colors. Turning the Background / Border cards off clears their
           layer instead of touching the picked colors, so flipping back restores them —
           and both the initial build and the per-press repaint route through here, so a
           disabled layer can't come back on the next keypress. */
        public UnityEngine.Color CellBg(bool held)
            => ShowBackground ? (held ? BgHeld : BgIdle).ToColor() : UnityEngine.Color.clear;
        public UnityEngine.Color CellBorder(bool held)
            => ShowBorder ? (held ? BorderHeld : BorderIdle).ToColor() : UnityEngine.Color.clear;
        public float CellBorderWidth => ShowBorder ? BorderWidth : 0f;

        // Ghost keys: keys whose press only spawns rain (no key cell, no count, no tile-hit).
        // Indexed against the top row's non-stat cells. Token "None" or empty = unassigned slot.
        public bool         GhostKeysEnabled = false;
        public List<string> GhostKeys        = null;
        public KvColor      GhostRainColor   = null;

        public void EnsureDefaults()
        {
            if (BgIdle    == null) BgIdle    = new KvColor { R = 0f,   G = 0f,   B = 0f,   A = 0.70f };
            if (BgHeld    == null) BgHeld    = new KvColor { R = 1f,   G = 1f,   B = 1f,   A = 1f };
            if (TxtIdle   == null) TxtIdle   = new KvColor { R = 1f,   G = 1f,   B = 1f,   A = 1f };
            if (TxtHeld   == null) TxtHeld   = new KvColor { R = 0f,   G = 0f,   B = 0f,   A = 1f };
            if (CountIdle == null) CountIdle = new KvColor { R = 0.7f, G = 0.7f, B = 0.7f, A = 1f };
            if (CountHeld == null) CountHeld = new KvColor { R = 0f,   G = 0f,   B = 0f,   A = 1f };
            if (RainShadowColor == null) RainShadowColor = new KvColor { R = 0f, G = 0f, B = 0f, A = 0.05f };
            if (RainGlowColor   == null) RainGlowColor   = new KvColor { R = 1f, G = 1f, B = 1f, A = 0.5f };
            if (BorderIdle      == null) BorderIdle      = new KvColor { R = 1f, G = 1f, B = 1f, A = 1f };
            if (BorderHeld      == null) BorderHeld      = new KvColor { R = 1f, G = 1f, B = 1f, A = 1f };
            if (Rows != null) foreach (var r in Rows) r?.EnsureDefaults();
        }
    }
}
