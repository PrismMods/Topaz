using System;
using System.Collections.Generic;
using UnityEngine;

namespace Topaz.UI
{
    // What the menu and the on-screen editors share: the settings, the loaded fonts and how a change is applied.
    internal static class UICore
    {
        public static Settings Settings { get; private set; }
        public static Action OnSettingsChanged { get; private set; }
        // Separate from OnSettingsChanged because Key Viewer structural changes
        // (add/remove preset, switch active preset) need a full layout rebuild, not just
        // ApplySettings's color/position re-push. Wired by MainClass.
        public static Action OnKeyViewerRebuild;
        public static IList<FontLoader.FontEntry> AvailableFonts { get; private set; } = new List<FontLoader.FontEntry>();

        public static void Initialize(Settings settings, Action onChanged, List<FontLoader.FontEntry> fonts)
        {
            Settings = settings;
            OnSettingsChanged = onChanged;
            AvailableFonts = fonts ?? new List<FontLoader.FontEntry>();
            Theme.ApplyAccent(new Color(settings.UiAccentR, settings.UiAccentG, settings.UiAccentB, 1f));
            // No fonts installed (the default — they ship as font packs) falls back to the game's
            // own localized asset rather than TMP's Latin-only default, which tofus Korean popups.
            var entry = FontLoader.Find(fonts, settings.UiFontName) ?? (AvailableFonts.Count > 0 ? AvailableFonts[0] : null);
            var font = entry?.TmpFont ?? GameFontApplier.GameFont;
            if (font != null) Theme.ApplyFont(font);
        }

        public static void ApplyScale(float scale) => Settings.UiScale = Mathf.Clamp(scale, 0.5f, 2f);

        public static void ApplyAccent(Color color)
        {
            Settings.UiAccentR = color.r;
            Settings.UiAccentG = color.g;
            Settings.UiAccentB = color.b;
            Theme.ApplyAccent(color);
        }

        public static void HandleUpdate()
        {
            // Alt+T, with the Prism chords (Alt+P settings, Alt+D debug). Through PrismBridge's
            // MacKeys wrappers: Unity drops letters while Option is held on macOS.
            bool alt = PrismBridge.KeyHeld(KeyCode.LeftAlt) || PrismBridge.KeyHeld(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr);
            if (PrismBridge.KeyDown(KeyCode.T) && alt) PrismBridge.ToggleMenu();
        }
    }
}
