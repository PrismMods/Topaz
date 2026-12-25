using System.Collections.Generic;
using System.IO;

namespace Topaz
{
    internal static class AttemptsStore
    {
        private static Dictionary<string, int> _data;
        private static string FilePath => Path.Combine(MainClass.ModPath, "TopazAttempts.txt");

        /* Full-attempt entries share same file via non-colliding key prefix. Level
           names/paths never start with "F::" on any real ADOFAI install */
        private const string FullPrefix = "F::";

        private static void EnsureLoaded()
        {
            if (_data != null) return;
            _data = new Dictionary<string, int>();
            string path = FilePath;
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadAllLines(path))
            {
                int sep = line.IndexOf('=');
                if (sep < 0) continue;
                string key = line.Substring(0, sep);
                if (int.TryParse(line.Substring(sep + 1), out int val))
                    _data[key] = val;
            }
        }

        public static int Get(string key)
        {
            if (key == null) return 0;
            EnsureLoaded();
            return _data.TryGetValue(key, out int v) ? v : 0;
        }

        // save: false when another write follows at once.
        public static void Set(string key, int value, bool save = true)
        {
            if (key == null) return;
            EnsureLoaded();
            _data[key] = value;
            if (save) Save();
        }

        public static int GetFull(string key)
        {
            return key == null ? 0 : Get(FullPrefix + key);
        }

        public static void SetFull(string key, int value)
        {
            if (key == null) return;
            Set(FullPrefix + key, value);
        }

        /* Best progress (0..1) shares the int store as basis points (percent × 100). */
        private const string BestPrefix = "B::";

        public static float GetBest(string key)
        {
            return key == null ? 0f : Get(BestPrefix + key) / 10000f;
        }

        public static void SetBest(string key, float t)
        {
            if (key == null) return;
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            Set(BestPrefix + key, (int)(t * 10000f + 0.5f));
        }

        /* A level's own song offset correction (LevelOffset), in song ms. Kept in microseconds, so
           what is left of a suggestion after applying it is really nothing. */
        private const string OffsetPrefix = "O::";

        public static double GetOffsetMs(string key)
        {
            return key == null ? 0.0 : Get(OffsetPrefix + key) / 1000.0;
        }

        public static void SetOffsetMs(string key, double ms)
        {
            if (key == null) return;
            int us = (int)System.Math.Round(ms * 1000.0);
            if (us != 0) { Set(OffsetPrefix + key, us); return; }
            EnsureLoaded();
            if (_data.Remove(OffsetPrefix + key)) Save();
        }

        /* One-time carry-over when a level's key scheme changes (e.g. path-based ->
           content hash). Moves both the regular and full-attempt entries from oldKey
           to newKey, but never clobbers an existing newKey. No-op if oldKey is null,
           equal to newKey, or absent. */
        public static void Migrate(string oldKey, string newKey)
        {
            if (oldKey == null || newKey == null || oldKey == newKey) return;
            EnsureLoaded();
            bool changed = false;
            changed |= Move(oldKey, newKey);
            changed |= Move(FullPrefix + oldKey, FullPrefix + newKey);
            changed |= Move(BestPrefix + oldKey, BestPrefix + newKey);
            changed |= Move(OffsetPrefix + oldKey, OffsetPrefix + newKey);
            if (changed) Save();
        }

        private static bool Move(string from, string to)
        {
            if (_data.ContainsKey(to) || !_data.TryGetValue(from, out int v)) return false;
            _data[to] = v;
            _data.Remove(from);
            return true;
        }

        // Attempts and bests. Offset corrections are not a count, so they stay.
        public static void ClearAll()
        {
            EnsureLoaded();
            foreach (string key in new List<string>(_data.Keys))
                if (!key.StartsWith(OffsetPrefix, System.StringComparison.Ordinal)) _data.Remove(key);
            Save();
        }

        private static bool _saveFailed;

        /* Runs inside game patches (level start, every hit): a failed write must not throw
           into the game, or the editor's Play and the input loop stop halfway. The counts
           stay in memory and go out with the next write that works. */
        private static void Save()
        {
            try
            {
                var lines = new List<string>();
                foreach (var kv in _data)
                    lines.Add(kv.Key + "=" + kv.Value);
                // Whole file, then swap: a crash mid-write must not cost every level's counts.
                string path = FilePath, tmp = path + ".tmp";
                File.WriteAllLines(tmp, lines.ToArray());
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                _saveFailed = false;
            }
            catch (System.Exception e)
            {
                if (_saveFailed) return;
                _saveFailed = true;
                TopazLog.Log("Attempts: save failed: " + e.Message);
            }
        }
    }
}
