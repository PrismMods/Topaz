using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace Topaz
{
    /* DM Note (github.com/DmNote-App/DmNote) preset.json ↔ KeyViewerPreset. Lossy both
       ways: DM Note places keys freely (dx/dy per key), Topaz in rows — import clusters
       keys by dy, export replays BuildPresetPanel's row math. Files live in <mod>/DmNote/,
       the same drop-in-folder flow as Profiles. Key names are DM Note's globalKey strings
       ("A", "LEFT SHIFT", "NUMPAD 5"); a few are bare Windows VK codes ("21" = Hangul). */
    internal static partial class DmNotePreset
    {
        private static string Dir => Path.Combine(MainClass.ModPath, "DmNote");

        internal static string DirPath()
        {
            try { Directory.CreateDirectory(Dir); } catch { }
            return Dir;
        }

        internal static List<string> ListFiles()
        {
            var result = new List<string>();
            try
            {
                if (Directory.Exists(Dir))
                    foreach (var f in Directory.GetFiles(Dir, "*.json"))
                        result.Add(Path.GetFileNameWithoutExtension(f));
            }
            catch (Exception e) { TopazLog.Log("DmNote: list failed: " + e.Message); }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        internal static bool Export(KeyViewerPreset preset, out string path, out string error)
        {
            path = null;
            error = null;
            string name = Profiles.SanitizeName(preset.Name);
            if (name.Length == 0) name = "preset";
            try
            {
                path = Path.Combine(DirPath(), name + ".json");
                File.WriteAllText(path, ToJson(preset).ToString(Newtonsoft.Json.Formatting.Indented));
                TopazLog.Log("DmNote: exported '" + preset.Name + "' to " + path);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                TopazLog.Log("DmNote: export failed: " + e);
                return false;
            }
        }

        internal static bool Import(string name, out KeyViewerPreset preset, out string error)
        {
            preset = null;
            error = null;
            try
            {
                string path = Path.Combine(Dir, name + ".json");
                if (!File.Exists(path)) { error = "File not found."; return false; }
                preset = FromJson(JObject.Parse(File.ReadAllText(path)), name);
                TopazLog.Log("DmNote: imported '" + name + "' (" + preset.Rows.Count + " rows)");
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                TopazLog.Log("DmNote: import failed: " + e);
                return false;
            }
        }

        // Debug-mode round trip of the active hand preset; logs when row/token shape drifts.
        internal static void SelfCheck()
        {
            var src = MainClass.Settings?.Hand;
            if (src == null) return;
            try
            {
                string a = Shape(src), b = Shape(FromJson(ToJson(src), src.Name));
                TopazLog.Debug(a == b ? "[dbg] DmNote round-trip OK: " + a
                                        : "[dbg] DmNote round-trip MISMATCH:\n  " + a + "\n  " + b);
            }
            catch (Exception e) { TopazLog.Log("[dbg] DmNote self-check failed: " + e.Message); }
        }

        private static string Shape(KeyViewerPreset p)
        {
            var rows = new List<string>();
            foreach (var r in p.Rows)
            {
                var t = new List<string>();
                foreach (var c in r.Cells) t.Add(c.Token);
                rows.Add(string.Join(" ", t));
            }
            return string.Join(" | ", rows);
        }
    }
}
