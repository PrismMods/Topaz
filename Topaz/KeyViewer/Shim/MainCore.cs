using System;
using Newtonsoft.Json.Linq;
using TopazKv.IO;
using TopazKv.IO.Interface;

namespace TopazKv.Core
{
    // Quartz's service root, as the mirrored key viewer calls it, backed by Topaz.
    internal static class MainCore
    {
        internal static readonly Logger Log = new Logger();
        internal static readonly PathService Paths = new PathService();
        internal static readonly Translator Tr = new Translator();
        internal static readonly TopazKv.Resource.ResourceManager Res = new TopazKv.Resource.ResourceManager();
        internal static readonly TopazKv.Resource.SpriteManager Spr = new TopazKv.Resource.SpriteManager();

        // Only the screen size the overlay positions were stored at (OverlayCalibration) lives here.
        private static SettingsFile<CoreSettings> _confMgr;
        internal static SettingsFile<CoreSettings> ConfMgr =>
            _confMgr ?? (Paths.RootPath == null ? null : _confMgr = SettingsFile<CoreSettings>.Loaded("KeyViewerCalibration.json"));
        internal static CoreSettings Conf => ConfMgr?.Data;
    }

    internal sealed class Logger
    {
        internal void Msg(string message) => Topaz.TopazLog.Log("[Topaz kv] " + message);
        internal void Wrn(string message) => Topaz.TopazLog.Log("[Topaz kv] warning: " + message);
        internal void Err(string message) => Topaz.TopazLog.Log("[Topaz kv] error: " + message);
    }

    // Key viewer files (KeyViewerLayout.json, KeyViewer.json, the library) land in Topaz's folder.
    internal sealed class PathService
    {
        internal string RootPath => Topaz.MainClass.ModPath;
    }

    internal sealed class Translator
    {
        internal string Get(string key, string fallback) => KvText.Get(key, fallback);
    }

    internal sealed class CoreSettings : ISettingsFile
    {
        public float CalibWidth;
        public float CalibHeight;

        public JToken Serialize() => new JObject { [nameof(CalibWidth)] = CalibWidth, [nameof(CalibHeight)] = CalibHeight };

        public void Deserialize(JToken token)
        {
            CalibWidth = IOUtils.Read(token, nameof(CalibWidth), CalibWidth);
            CalibHeight = IOUtils.Read(token, nameof(CalibHeight), CalibHeight);
        }
    }
}
