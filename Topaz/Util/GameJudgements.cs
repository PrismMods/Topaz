using System;
using System.Reflection;
using UnityEngine;

namespace Topaz
{
    /* ADOFAI 3.4.0 added its own "Hide Judgment Text" and "Judgment Text Scale" settings. Where they
       exist Topaz shows and writes those, and keeps its own switches only for the kinds the chosen
       preset leaves showing: the game can't hide just misses or just deaths. By name: 3.3 and older have neither the properties nor the preset enum. */
    internal static partial class GameJudgements
    {
        private const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
        private static readonly PropertyInfo _hide = typeof(Persistence).GetProperty("hideHitMargin", Static);
        private static readonly PropertyInfo _scale = typeof(Persistence).GetProperty("hitMarginTextScale", Static);
        private static readonly PropertyInfo _competitive = typeof(Persistence).GetProperty("enableCompetitiveMode", Static);

        internal static readonly bool BuiltIn = _hide != null && _scale != null && _competitive != null;

        // HitMarginHidePreset, by value.
        internal static readonly string[] PresetNames =
            { "Nothing", "XPerfects", "Perfects", "Perfects and E/LPerfects", "Everything but misses", "All judgements" };

        internal static int Hide
        {
            get => Convert.ToInt32(_hide.GetValue(null, null));
            set => Write(_hide, Enum.ToObject(_hide.PropertyType, value), value == 0);
        }

        internal static float Scale
        {
            get => MinScale + ScaleStep * Convert.ToInt32(_scale.GetValue(null, null));
            set => Write(_scale, ScaleSteps(value), value == 1f);
        }

        // Both settings read as their defaults until the game's Competitive Mode is on; that switch
        // only reveals settings (3.4.0 IL: no judging code reads it).
        private static void Write(PropertyInfo setting, object value, bool isDefault)
        {
            if (!isDefault) _competitive.SetValue(null, true, null);
            setting.SetValue(null, value, null);
            typeof(Persistence).GetMethod("Save", new[] { typeof(bool) })?.Invoke(null, new object[] { false });
        }

        // Once: carry what the player had set in Topaz over, never over a choice made in the game.
        internal static void Migrate(Settings s)
        {
            if (!BuiltIn || s.JudgementsMovedToGame) return;
            try
            {
                if (s.HideUiEnabled && s.HideJudgementsEnabled && Hide == 0)
                {
                    int preset = PresetFor(s.HideJudgementsAll, s.HideJudgementsXPerfect, s.HideJudgementsPerfect,
                                           s.HideJudgementsELPerfect, s.HideJudgementsEarlyLate);
                    if (preset != 0) Hide = preset;
                    // What the preset hides is the game's from here on: picking a narrower one shows it again.
                    if (preset >= 1) s.HideJudgementsXPerfect = false;
                    if (preset >= 2) s.HideJudgementsPerfect = false;
                    if (preset >= 3) s.HideJudgementsELPerfect = false;
                    if (preset >= 4) s.HideJudgementsEarlyLate = false;
                    if (preset >= 5) s.HideJudgementsMiss = s.HideJudgementsDeath = false;
                    s.HideJudgementsEnabled = s.HideJudgementsXPerfect || s.HideJudgementsPerfect || s.HideJudgementsELPerfect
                                              || s.HideJudgementsEarlyLate || s.HideJudgementsMiss || s.HideJudgementsDeath;
                }
                if (!Mathf.Approximately(s.GameJudgementScale, 1f) && Mathf.Approximately(Scale, 1f)) Scale = s.GameJudgementScale;
                s.JudgementsMovedToGame = true;
            }
            catch (Exception e) { TopazLog.Log("Judgement settings: carry-over failed: " + e.Message); }
        }
    }
}
