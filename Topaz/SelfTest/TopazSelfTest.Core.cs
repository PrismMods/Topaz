#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Topaz
{
    /* Debug-only in-game self-test. A marker file "selftest" in the mod folder (one group name per
       line) arms it; on the first level-select scene the harness deletes the marker, runs the
       groups, writes selftest.log (MODE first, DONE last) and quits the game a second later. */
    internal static partial class TopazSelfTest
    {
        private static bool _armed = true;
        private static int _pass, _fail;

        private static string LogPath => Path.Combine(MainClass.ModPath, "selftest.log");

        private sealed class Runner : MonoBehaviour { }

        internal static void Tick()
        {
            if (!_armed || SceneManager.GetActiveScene().name != "scnLevelSelect") return;
            _armed = false;
            string marker = Path.Combine(MainClass.ModPath, "selftest");
            if (!File.Exists(marker)) return;
            string[] names = File.ReadAllLines(marker).Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
            File.Delete(marker);
            var go = new GameObject("TopazSelfTestRunner") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>().StartCoroutine(Run(names));
        }

        internal static void Check(string name, bool ok, string why = null)
        {
            if (ok) _pass++; else _fail++;
            Write((ok ? "PASS " : "FAIL ") + name + (ok || why == null ? "" : " - " + why));
        }

        internal static void Info(string line) => Write("INFO " + line);

        internal static void Perf(string name, double value, string unit) =>
            Write("[perf] " + name + " " + value.ToString("0.###", CultureInfo.InvariantCulture) + " " + unit);

        // Restores Topaz's settings after body, pass or fail: an XML snapshot (the format Settings.xml
        // and profiles use) copied back field by field into the live object.
        internal static IEnumerator Guard(Func<IEnumerator> body)
        {
            var xml = new XmlSerializer(typeof(Settings));
            var saved = new StringWriter();
            xml.Serialize(saved, MainClass.Settings);
            try { yield return body(); }
            finally
            {
                using (var r = new StringReader(saved.ToString()))
                    Profiles.CopyInto((Settings)xml.Deserialize(r), MainClass.Settings);
            }
        }

        // Appended line by line so a run that hangs or crashes still leaves its evidence.
        private static void Write(string line) => File.AppendAllText(LogPath, line + "\n");

        private static IEnumerator Run(string[] names)
        {
            if (names.Length == 0) names = Groups.Select(g => g.Name).ToArray();
            File.WriteAllText(LogPath, "MODE topaz " + MainClass.Version + " groups=" + string.Join(",", names) + "\n");
            try { KeepPlayData(); } catch (Exception e) { Check("harness.play-data-kept", false, e.Message); }
            TopazLog.Log("[selftest] running " + string.Join(",", names));
            yield return new WaitForSecondsRealtime(1f);
            foreach (string name in names)
            {
                var group = Groups.FirstOrDefault(g => g.Name == name);
                if (group.Body == null) { Check(name, false, "unknown group"); continue; }
                yield return Step(name, () => Guard(group.Body));
            }
            Write("DONE pass=" + _pass + " fail=" + _fail);
            TopazLog.Log("[selftest] DONE pass=" + _pass + " fail=" + _fail);
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        /* The player's play data as the run finds it, copied to selftest-keep/: Topaz's counts and the Stats
           mod's folder (Stats records the editor plays below as the player's). tools/rig-topaz.sh post puts
           the copy back, and only while "session" still is TopazLog.txt's first line: a later game starts
           that log afresh, and what the player did in it must stay. */
        private static void KeepPlayData()
        {
            string keep = Path.Combine(MainClass.ModPath, "selftest-keep"), tmp = keep + ".tmp";
            foreach (string old in new[] { keep, tmp }) if (Directory.Exists(old)) Directory.Delete(old, true);
            string game = Path.GetFullPath(Path.Combine(MainClass.ModPath, "..", ".."));
            Copy(MainClass.ModPath, Path.Combine(tmp, "Topaz"), f => f == "keycounts.txt" || f == "TopazAttempts.txt");
            Copy(Path.Combine(game, "PrismStats"), Path.Combine(tmp, "PrismStats"), f => !f.StartsWith("frames"));
            File.WriteAllText(Path.Combine(tmp, "session"),
                File.ReadLines(Path.Combine(MainClass.ModPath, "TopazLog.txt")).First() + "\n");
            Directory.Move(tmp, keep); // whole or not there: post takes a file the copy lacks for the run's own
        }

        private static void Copy(string from, string to, Func<string, bool> wanted)
        {
            Directory.CreateDirectory(to);
            if (!Directory.Exists(from)) return;
            foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                string name = file.Substring(from.Length + 1);
                if (!wanted(name)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(to, name)));
                File.Copy(file, Path.Combine(to, name));
            }
        }

        // Steps a group by hand so an exception anywhere in it, nested iterators included, becomes
        // one FAIL; each iterator is disposed so its finally (a Guard's restore) still runs.
        private static IEnumerator Step(string name, Func<IEnumerator> body)
        {
            var steps = new Stack<IEnumerator>();
            try { steps.Push(body()); }
            catch (Exception e) { Check(name, false, e.GetType().Name + ": " + e.Message); yield break; }
            while (steps.Count > 0)
            {
                IEnumerator top = steps.Peek();
                bool more;
                try { more = top.MoveNext(); }
                catch (Exception e)
                {
                    Check(name, false, e.GetType().Name + ": " + e.Message);
                    while (steps.Count > 0)
                    {
                        try { (steps.Pop() as IDisposable)?.Dispose(); }
                        catch (Exception d) { Check(name + " cleanup", false, d.GetType().Name + ": " + d.Message); }
                    }
                    yield break;
                }
                if (!more) { steps.Pop(); continue; }
                if (top.Current is IEnumerator inner) { steps.Push(inner); continue; }
                yield return top.Current;
            }
        }
    }
}
#endif
