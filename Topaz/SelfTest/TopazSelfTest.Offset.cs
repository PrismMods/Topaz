#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using Topaz.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        /* The suggested offset, on the editor's empty chart: made-up hits 8 ms late, a real fail, then
           the window's buttons through the game's own EventSystem, for this level and for the
           game, then a cleared run with the player's own graph layout. Leaves selftest-offset-*.png.
           Puts the player's audio presets back. */
        private static IEnumerator SuggestedOffset()
        {
            var o = Overlay.Instance;
            var s = MainClass.Settings;
            var own = (s.TimingGraphResultsPos, s.TimingGraphX, s.TimingGraphY, s.TimingGraphScale, s.TimingGraphRotation);
            s.ShowOverlay = true;
            s.ShowTimingGraph = true;
            (s.TimingGraphResultsPos, s.TimingGraphX, s.TimingGraphY, s.TimingGraphScale, s.TimingGraphRotation) = (false, 0.5f, 0.14f, 1f, 0f);
            o.ApplyTimingGraph(s);
            var presets = new List<CalibrationPreset>(scrConductor.userPresets);
            var preset = scrConductor.currentPreset;
            bool auto = RDC.auto;
            try
            {
                SceneManager.LoadScene("scnEditor");
                for (int i = 0; i < 180; i++) yield return null;
                RDC.auto = false;
                var ed = ADOBase.editor;
                Check("offset.editor", ed != null);
                if (ed == null) yield break;

                yield return PlayTo(ed, OffsetSuggestion.MinHits - 1);
                double plain = scrConductor.instance.addoffset;
                Check("offset.level-known", LevelOffset.HasLevel);
                Check("offset.too-few-hits", !OffsetCard.Shown);

                yield return PlayTo(ed, 60);
                Check("offset.shown-after-fail", OffsetCard.Shown, scrController.instance.state.ToString());
                yield return new WaitForSecondsRealtime(0.4f);   // it moves into place
                CheckPlace("button");
                Check("offset.keys-stay-the-games", !PrismLib.UI.Toolkit.InputGate.Blocking && !Facet.Input.AnyWindowOpen);
                Check("offset.cursor", Cursor.visible);
                yield return Shot("selftest-offset-button.png");
                Check("offset.click-apply", OffsetCard.Press(1));
                yield return null; yield return null;
                CheckPlace("choose");
                yield return Shot("selftest-offset-choose.png");
                Check("offset.click-level", OffsetCard.Press(1));
                yield return null;
                yield return Shot("selftest-offset-saved.png");
                Check("offset.level-saved", Math.Abs(LevelOffset.LevelMs - 8.0 * LevelOffset.Pitch) < 0.01, LevelOffset.LevelMs.ToString());
                Check("offset.input-untouched", scrConductor.currentPreset.inputOffset == preset.inputOffset);
                Check("offset.not-moved-mid-attempt", scrConductor.instance.addoffset == plain);
                Check("offset.nothing-left", !o.Offsets.TrySuggest(out _));

                double want = plain + LevelOffset.LevelMs / 1000.0;
                for (int i = 0; i < 2; i++)   // twice: a retry must not add it again
                {
                    yield return PlayTo(ed, 0);
                    Check("offset.level-applied " + i, Math.Abs(scrConductor.instance.addoffset - want) < 1e-6,
                          scrConductor.instance.addoffset + " want " + want);
                }
                LevelOffset.SetLevel(0);
                yield return PlayTo(ed, 60);
                Check("offset.level-reset", Math.Abs(scrConductor.instance.addoffset - plain) < 1e-6);

                yield return new WaitForSecondsRealtime(0.4f);
                Check("offset.click-apply-2", OffsetCard.Press(1));
                yield return null; yield return null;
                Check("offset.click-all", OffsetCard.Press(0));
                Check("offset.input-saved", scrConductor.currentPreset.inputOffset == preset.inputOffset + 8,
                      preset.inputOffset + " to " + scrConductor.currentPreset.inputOffset);
                Check("offset.nothing-left-2", !o.Offsets.TrySuggest(out _));
                for (int i = 0; i < 5; i++) yield return null;
                Check("offset.message-stays", OffsetCard.Shown);
                ed.SwitchToEditMode(false);
                for (int i = 0; i < 30; i++) yield return null;
                Check("offset.gone-after", !OffsetCard.Shown);

                (s.TimingGraphResultsPos, s.TimingGraphX, s.TimingGraphY, s.TimingGraphScale, s.TimingGraphRotation) = own;
                o.ApplyTimingGraph(s);
                yield return PlayTo(ed, 60, -12f, States.Won);
                Check("offset.not-after-clear", !OffsetCard.Shown, scrController.instance.state.ToString());
            }
            finally
            {
                LevelOffset.SetLevel(0);
                scrConductor.userPresets.Clear();
                scrConductor.userPresets.AddRange(presets);
                scrConductor.currentPreset = preset;
                Persistence.WriteSaveToDisk();
                RDC.auto = auto;
            }
        }

        /* In an official level: not in play and not in the pause menu, but after a death. The
           game writes the level into the player's save on entry: back User/ up around a run. */
        private static IEnumerator OffsetPaused()
        {
            var o = Overlay.Instance;
            var s = MainClass.Settings;
            s.ShowOverlay = true;
            s.ShowTimingGraph = true;
            o.ApplyTimingGraph(s);
            scrController.instance.EnterLevel("1-1", false);
            float until = Time.unscaledTime + 30f;
            while ((scrController.instance == null || !scrController.instance.gameworld) && Time.unscaledTime < until) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            double plain = scrConductor.instance.addoffset;
            Check("offset-pause.no-music-yet", !LevelOffset.HasLevel);
            LevelOffset.SetLevel(20);   // before the first key press, as the menu may
            yield return PressStart();
            Check("offset-pause.level-known", LevelOffset.HasLevel, scrController.instance.levelName);
            Check("offset-pause.official-applied", Math.Abs(scrConductor.instance.addoffset - plain - 0.02) < 1e-6,
                  plain + " to " + scrConductor.instance.addoffset);
            RDC.auto = true;
            for (int i = 0; i < 60; i++) o.OnHitOffset(8f, Margins.XPerfect);
            Check("offset-pause.autoplay-ignored", !o.Offsets.TrySuggest(out _));
            RDC.auto = false;
            for (int i = 0; i < 60; i++) o.OnHitOffset(8f, Margins.XPerfect);
            yield return null;
            Check("offset-pause.not-while-playing", !OffsetCard.Shown);
            scrController.instance.TogglePauseGame();
            yield return new WaitForSecondsRealtime(1f);
            Check("offset-pause.not-while-paused", !OffsetCard.Shown, "paused " + scrController.instance.paused);
            scrController.instance.TogglePauseGame();
            yield return Until(States.Fail2);
            yield return new WaitForSecondsRealtime(0.5f);
            Check("offset-pause.shown-after-death", OffsetCard.Shown, scrController.instance.state.ToString());
            CheckPlace("official");
            s.TimingGraphSuggestOffset = false;
            yield return null; yield return null;
            Check("offset-pause.switched-off", !OffsetCard.Shown);
            s.TimingGraphSuggestOffset = true;
            yield return new WaitForSecondsRealtime(0.5f);
            Check("offset-pause.click-ignore", OffsetCard.Press(0));
            yield return null; yield return null;
            Check("offset-pause.ignored", !OffsetCard.Shown);
            LevelOffset.SetLevel(0);
            GCS.internalLevelName = null;   // left by hand, not through the game's exit: the editor would still be "1-1"
        }

        private static bool _startKey;

        // The "press any key" of an official level.
        private static IEnumerator PressStart()
        {
            _startKey = true;
            float until = Time.unscaledTime + 10f;
            while (!LevelOffset.HasLevel && Time.unscaledTime < until) yield return null;
            _startKey = false;
        }

        [HarmonyLib.HarmonyPatch(typeof(scrPlayer), "ValidInputWasTriggered")]
        private static class StartKeyPatch
        {
            public static void Postfix(ref bool __result) => __result |= _startKey;
        }

        // All of it on the screen.
        private static void CheckPlace(string what) => Check("offset.place " + what, OffsetCard.OnScreen());

        private static IEnumerator Until(States state)
        {
            float until = Time.unscaledTime + 20f;
            while (scrController.instance.state != state && Time.unscaledTime < until) yield return null;
        }

        // One play-test with made-up hits: left alone it fails, on autoplay it clears.
        private static IEnumerator PlayTo(scnEditor ed, int hits, float ms = 8f, States end = States.Fail2)
        {
            RDC.auto = false;
            ed.SwitchToEditMode(false);
            for (int i = 0; i < 30; i++) yield return null;
            ed.Play();
            for (int i = 0; i < 30; i++) yield return null;
            for (int i = 0; i < hits; i++) Overlay.Instance.OnHitOffset(ms, Margins.XPerfect);
            RDC.auto = end == States.Won;
            yield return Until(end);
            for (int i = 0; i < 5; i++) yield return null;
        }
    }
}
#endif
