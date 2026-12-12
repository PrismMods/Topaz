// Mirrored from Quartz (GPL-3.0), Quartz/Features/KeyViewer/Layout/KvStore.Transfer.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace TopazKv.Features.KeyViewer.Layout;
internal static partial class KvStore {
    internal const string QkvExtension = ".qkv";
    private const string DefaultQkvExportName = "quartz-keyviewer-preset.qkv";
    private const string QkvFilterName = "Quartz KeyViewer Preset";
    internal const string SettingsKey = "quartzSettings";
    private const string FormatKey = "quartzFormat";
    private const int FormatVersion = 1;
    private static readonly string[] TransferableSettings = [
        nameof(KeyViewerSettings.Enabled),
        nameof(KeyViewerSettings.ShowOutsideGame),
        nameof(KeyViewerSettings.SyncToKeyLimiter),
        nameof(KeyViewerSettings.CountFormatting),
        nameof(KeyViewerSettings.IndependentInput),
        nameof(KeyViewerSettings.TabubEnabled),
        nameof(KeyViewerSettings.TabubPercent),
        nameof(KeyViewerSettings.TabubImagePath),
        nameof(KeyViewerSettings.TabubOffsetX),
        nameof(KeyViewerSettings.TabubOffsetY),
        nameof(KeyViewerSettings.TabubScale),
        nameof(KeyViewerSettings.DmOffsetX),
        nameof(KeyViewerSettings.DmOffsetY),
        nameof(KeyViewerSettings.DmScale),
        nameof(KeyViewerSettings.DmFootOffsetX),
        nameof(KeyViewerSettings.DmFootOffsetY),
        nameof(KeyViewerSettings.DmFootScale),
        nameof(KeyViewerSettings.DmFootRelative),
        nameof(KeyViewerSettings.DmNoteEffect),
        nameof(KeyViewerSettings.DmNoteSpeed),
        nameof(KeyViewerSettings.DmTrackHeight),
        nameof(KeyViewerSettings.DmNoteReverse),
        nameof(KeyViewerSettings.DmShowCounter),
        nameof(KeyViewerSettings.DmFadePx),
        nameof(KeyViewerSettings.DmDelayedNoteEnabled),
        nameof(KeyViewerSettings.DmShortNoteThresholdMs),
        nameof(KeyViewerSettings.DmKeyDisplayDelayMs),
        nameof(KeyViewerSettings.DmMinLitMs),
        nameof(KeyViewerSettings.DmCssEnabled),
        nameof(KeyViewerSettings.DmCssText),
        nameof(KeyViewerSettings.DmCssPath),
    ];
    internal static string BuildExportJson(KvExportFormat format) {
        JObject root = ExportRoot();
        foreach(string note in KvExportEmbedding.EmbedLocalImages(root)) Msg(note);
        KvExportShaping.Shape(root, format);
        if(format == KvExportFormat.Quartz) AttachSettings(root);
        return root.ToString(Formatting.Indented);
    }
    private static JObject ExportRoot() {
        JObject root = JObject.Parse(Current.ToJson(true));
        KvExportShaping.KeepOnlyTab(root, Current.SelectedTab, Current.SelectedFootTab);
        return root;
    }
    internal static List<string> DmNoteGaps() {
        try {
            return KvExportShaping.DetectDmNoteGaps(ExportRoot());
        } catch(Exception e) {
            Msg("DM Note compatibility scan failed: " + e.Message);
            return [];
        }
    }
    private static void AttachSettings(JObject root) {
        KeyViewerSettings conf = KeyViewerOverlay.Conf;
        if(conf == null) return;
        try {
            if(conf.Serialize() is not JObject settings) return;
            root[SettingsKey] = settings;
            root[FormatKey] = FormatVersion;
        } catch(Exception e) {
            Msg("Could not attach settings to the export: " + e.Message);
        }
    }
    internal static int ApplyTransferSettings(JObject importedRoot) {
        if(importedRoot?[SettingsKey] is not JObject imported) return 0;
        KeyViewerSettings conf = KeyViewerOverlay.Conf;
        if(conf == null) return 0;
        try {
            if(conf.Serialize() is not JObject live) return 0;
            int applied = 0;
            foreach(string key in TransferableSettings) {
                JToken value = imported[key];
                if(value == null || value.Type == JTokenType.Null) continue;
                live[key] = value.DeepClone();
                applied++;
            }
            if(applied == 0) return 0;
            if(imported[nameof(KeyViewerSettings.DmFootRelative)] == null)
                live[nameof(KeyViewerSettings.DmFootRelative)] = false;
            conf.Deserialize(live);
            KeyViewerOverlay.Save();
            return applied;
        } catch(Exception e) {
            Err("Could not apply the imported settings: " + e);
            return 0;
        }
    }
}
