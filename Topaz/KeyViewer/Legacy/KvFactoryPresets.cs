using System.Collections.Generic;

namespace Topaz
{
    // The row key viewer's factory presets: what a fresh install seeds, and what the
    // converter's tests run over.
    internal static class KvFactoryPresets
    {
        internal static List<KeyViewerPreset> Hand() => new List<KeyViewerPreset>
        {
            Make10kHandPreset(),
            Make12kHandPreset(),
            Make16kHandPreset(),
        };

        internal static List<KeyViewerPreset> Foot() => new List<KeyViewerPreset>
        {
            Make2kFootPreset(),
            Make4kFootPreset(),
            Make8kFootPreset(),
            Make16kFootPreset(),
        };

        // Shorthand builder for default-preset rows. Tokens are space-separated; append `:Label` to
        // override the displayed text (e.g. `Backspace:Back`).
        private static KeyViewerRow Row(string tokens, float height, KvColor rain = null)
        {
            var cells = new List<KeyViewerCell>();
            foreach (var raw in tokens.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string tok = raw;
                string lbl = null;
                int c = raw.IndexOf(':');
                if (c > 0 && c < raw.Length - 1) { tok = raw.Substring(0, c); lbl = raw.Substring(c + 1); }
                cells.Add(new KeyViewerCell { Token = tok, Label = lbl });
            }
            return new KeyViewerRow { Cells = cells, Height = height, RainColor = rain };
        }

        private static readonly KvColor BlueRain = new KvColor { R = 0.20f, G = 0.60f, B = 1.00f, A = 1f };

        private static KeyViewerPreset Make10kHandPreset() => new KeyViewerPreset
        {
            Name = "10k",
            Rows = new List<KeyViewerRow>
            {
                Row("Tab 1 2 E P = Backspace \\", 60f),
                Row("KPS Space ,:RAlt Total", 45f, BlueRain),
            }
        };

        private static KeyViewerPreset Make12kHandPreset() => new KeyViewerPreset
        {
            Name = "12k",
            Rows = new List<KeyViewerRow>
            {
                Row("Tab 1 2 E P = Backspace \\", 60f),
                Row("KPS C Space ,:RAlt . Total", 45f, BlueRain),
            }
        };

        private static KeyViewerPreset Make16kHandPreset() => new KeyViewerPreset
        {
            Name = "16k",
            Rows = new List<KeyViewerRow>
            {
                Row("Tab 1 2 E P = Backspace \\", 60f),
                Row("`:Caps LShift C Space ,:RAlt . RShift Enter", 60f, BlueRain),
                Row("KPS Total", 35f),
            }
        };

        private static KeyViewerPreset Make2kFootPreset() => new KeyViewerPreset
        {
            Name = "2k",
            KeyWidth = 30f, Gap = 2f, X = 0.3f, Y = 0.01f,
            LabelSize = 14, CountSize = 8, ShowCount = false,
            Rows = new List<KeyViewerRow> { Row("F8 F3", 30f) }
        };

        private static KeyViewerPreset Make4kFootPreset() => new KeyViewerPreset
        {
            Name = "4k",
            KeyWidth = 30f, Gap = 2f, X = 0.3f, Y = 0.01f,
            LabelSize = 14, CountSize = 8, ShowCount = false,
            Rows = new List<KeyViewerRow> { Row("F8 F7 F3 F2", 30f) }
        };

        private static KeyViewerPreset Make8kFootPreset() => new KeyViewerPreset
        {
            Name = "8k",
            KeyWidth = 30f, Gap = 2f, X = 0.3f, Y = 0.01f,
            LabelSize = 14, CountSize = 8, ShowCount = false,
            Rows = new List<KeyViewerRow> { Row("F8 F7 F6 F5 F4 F3 F2 F1", 30f) }
        };

        private static KeyViewerPreset Make16kFootPreset() => new KeyViewerPreset
        {
            Name = "16k",
            KeyWidth = 30f, Gap = 2f, X = 0.3f, Y = 0.01f,
            LabelSize = 14, CountSize = 8, ShowCount = false,
            Rows = new List<KeyViewerRow>
            {
                Row("F8 F7 F6 F5 F4 F3 F2 F1", 30f),
                Row("0 9 8 7 6 5 4 3", 30f),
            }
        };
    }
}
