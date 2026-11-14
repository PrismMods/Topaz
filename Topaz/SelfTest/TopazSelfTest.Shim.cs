#if DEBUG
using System;
using System.Collections;
using TopazKv.Compat.Game;
using TopazKv.Core;
using TopazKv.Features.Overlay;
using KvPrismBridge = TopazKv.Prism.PrismBridge;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // The Quartz service stand-ins the mirrored key viewer calls.
        private static IEnumerator KvShim()
        {
            var s = MainClass.Settings;
            Check("kv-shim.paths", MainCore.Paths.RootPath == MainClass.ModPath, MainCore.Paths.RootPath);

            s.PanelLanguage = 1;
            string en = KvText.Get("SECTION_KEY_VIEWER", "x");
            Check("kv-shim.text-en", en != "x", en);
            Check("kv-shim.text-core", KvText.Get("ANCHOR_TOP_LEFT", "x") != "x");
            s.PanelLanguage = 2;
            string ko = KvText.Get("SECTION_KEY_VIEWER", "x");
            Check("kv-shim.text-ko", ko != "x" && ko != en, ko);

            bool suppress = Settings.ExternalEditorSuppress;
            try
            {
                Settings.ExternalEditorSuppress = false;
                s.HideAllUI = false;
                s.ShowKeyViewer = true;
                Check("kv-shim.switch-on", OverlaySwitch.Enabled);
                s.ShowKeyViewer = false;
                Check("kv-shim.switch-off", !OverlaySwitch.Enabled);
                s.ShowKeyViewer = true;
                s.HideUiEnabled = true;
                s.HideAllUI = true;
                Check("kv-shim.switch-hide-all", !OverlaySwitch.Enabled);
                s.HideAllUI = false;
                Settings.ExternalEditorSuppress = true;
                Check("kv-shim.switch-editor", !OverlaySwitch.Enabled);
            }
            finally { Settings.ExternalEditorSuppress = suppress; }

            bool inside = false;
            KvPrismBridge.Exempt(() => inside = KeyLimiter.RawReadExempt);
            Check("kv-shim.exempt", inside && !KeyLimiter.RawReadExempt);

            Info("file dialog " + FileDialog.Available);
            yield break;
        }
    }
}
#endif
