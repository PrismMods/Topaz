using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Topaz
{
    /* Timing graph — a histogram of this attempt's hit offsets, osu!-style: x is the offset in
       ms (early left, late right, zero at the centre line), y is how many hits landed there.

       Its own canvas, like the FPS display, because the stats canvas is switched off
       wholesale whenever no stat row is enabled or the game pauses, and a deactivated parent
       takes every child with it. The graph has to outlive both: it is meant to stay up over
       the results screen. It hides on OnLevelEnd, whose triggers are StartLoadingScene, the
       WipeToBlack out of the win screen, a state change to None, and the editor's
       ResetScene — none of them fire on REACHING the results, so inLevel holds through them.

       Redrawn on each hit rather than per frame — the data only changes on a hit. Every
       column is always drawn, empty ones as a thin stub, so the axis and the colours read
       even before a bucket has a hit in it.

       The axis ends at the game's counted window (HitOffsets.Windows) and each column takes
       the colour of the judgement its offset earns there, so neither moves during a run. A
       slow tile's window is wider than that in ms; its hits past the end pile into one extra
       column on each side. Thin lines and ms numbers mark the windows. */
    public partial class Overlay
    {
        private const float GraphLabelDrop = 10f;   // label centre below the baseline; clears the graph rotated too
        private const float GraphLabelGap = 17f;    // labels closer than this would overlap; the inner one hides
        private const float GraphStubHeight = 2f;   // an empty column still shows its colour
        private const int GraphMinBuckets = 4, GraphMaxBuckets = 240;

        // The results editor needs the graph on screen while positioning it, with no level
        // running. Same role _editMode plays for the LocationEditor.
        internal bool GraphPreview { get; set; }
        // Which placement the editor is currently editing: the results one, or the play one.
        internal bool GraphPreviewResults { get; set; }

        /* 0 = play placement, 1 = results placement. Eased toward its target each frame so
           the graph slides across on level complete instead of jumping. */
        private float _graphBlend;
        internal RectTransform TimingGraphRect => _graphRect;

        private GameObject _graphCanvas;
        private RectTransform _graphRect;
        private Image[] _graphBars;
        private Image _graphCentre;
        private Image _graphBg;
        // Window marks, early side then late side of: counted, perfect, pure perfect, XPerfect.
        private readonly Image[] _graphTicks = new Image[8];
        private readonly TextMeshProUGUI[] _graphLabels = new TextMeshProUGUI[9];   // one per tick, then 0
        private TimingWindows _graphTickWin;
        private float _graphTickWidth = -1f;
        private float _graphLabelRot = float.NaN;

        private void MakeTimingGraph()
        {
            _graphCanvas = new GameObject("TimingGraphCanvas");
            _graphCanvas.transform.SetParent(transform);
            var c = _graphCanvas.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 999;
            ConfigureScaler(_graphCanvas.AddComponent<CanvasScaler>());

            var root = new GameObject("TimingGraph", typeof(RectTransform));
            root.transform.SetParent(_graphCanvas.transform, false);
            _graphRect = (RectTransform)root.transform;
            _graphRect.pivot = new Vector2(0.5f, 0.5f);

            _graphBg = root.AddComponent<Image>();
            _graphBg.color = new Color(0f, 0f, 0f, 0.35f);
            _graphBg.raycastTarget = false;

            // Zero line, drawn over the bars so it stays visible under a tall centre bucket.
            var z = new GameObject("Zero", typeof(RectTransform));
            z.transform.SetParent(root.transform, false);
            var zr = (RectTransform)z.transform;
            zr.anchorMin = new Vector2(0.5f, 0f);
            zr.anchorMax = new Vector2(0.5f, 1f);
            zr.pivot = new Vector2(0.5f, 0.5f);
            zr.sizeDelta = new Vector2(1.5f, 0f);
            _graphCentre = z.AddComponent<Image>();
            _graphCentre.color = new Color(1f, 1f, 1f, 0.6f);
            _graphCentre.raycastTarget = false;

            for (int i = 0; i < _graphTicks.Length; i++)
            {
                var t = new GameObject("Tick" + i, typeof(RectTransform));
                t.transform.SetParent(root.transform, false);
                var tr = (RectTransform)t.transform;
                tr.pivot = new Vector2(0.5f, 0.5f);
                tr.sizeDelta = new Vector2(1f, 0f);
                _graphTicks[i] = t.AddComponent<Image>();
                _graphTicks[i].color = new Color(1f, 1f, 1f, 0.3f);
                _graphTicks[i].raycastTarget = false;
            }

            // Below the baseline, outside the graph, so no column covers them.
            for (int i = 0; i < _graphLabels.Length; i++)
            {
                var l = new GameObject("TickLabel" + i, typeof(RectTransform));
                l.transform.SetParent(root.transform, false);
                var lr = (RectTransform)l.transform;
                lr.pivot = new Vector2(0.5f, 0.5f);
                lr.sizeDelta = Vector2.zero;
                var txt = l.AddComponent<TextMeshProUGUI>();
                txt.fontSize = 9f;   // "+25" and "+21" fit side by side on Strict at the default width
                txt.color = new Color(1f, 1f, 1f, 0.85f);
                txt.alignment = TextAlignmentOptions.Center;
                txt.enableWordWrapping = false;
                txt.overflowMode = TextOverflowModes.Overflow;
                txt.raycastTarget = false;
                AddShadow(l);
                _graphLabels[i] = txt;
            }
            _graphLabels[8].text = "0";

            _graphCanvas.SetActive(false);
            BuildGraphBars(MainClass.Settings != null ? MainClass.Settings.TimingGraphBuckets : 60);
        }

        /* The column pool, rebuilt whenever the bucket count changes: the buckets plus one
           off-scale column at each end. Bars are anchored to the bottom edge with height set per
           redraw; the zero line and window marks are re-raised afterwards so they always draw
           over them. */
        private void BuildGraphBars(int count)
        {
            if (_graphRect == null) return;
            count = Mathf.Clamp(count, GraphMinBuckets, GraphMaxBuckets) + 2;

            if (_graphBars != null)
                foreach (var old in _graphBars)
                    if (old != null) Destroy(old.gameObject);

            _graphBars = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var b = new GameObject("Bar" + i, typeof(RectTransform));
                b.transform.SetParent(_graphRect, false);
                var r = (RectTransform)b.transform;
                r.anchorMin = new Vector2((float)i / count, 0f);
                r.anchorMax = new Vector2((float)(i + 1) / count, 0f);
                r.pivot = new Vector2(0.5f, 0f);
                r.offsetMin = new Vector2(0.5f, 0f);   // hairline gap between columns
                r.offsetMax = new Vector2(-0.5f, 0f);
                var img = b.AddComponent<Image>();
                img.raycastTarget = false;
                _graphBars[i] = img;
            }
            if (_graphCentre != null) _graphCentre.transform.SetAsLastSibling();
            foreach (var t in _graphTicks) if (t != null) t.transform.SetAsLastSibling();
            foreach (var l in _graphLabels) if (l != null) l.transform.SetAsLastSibling();
            _graphTickWidth = -1f;   // the columns moved: place the marks again
            RedrawTimingGraph();
        }

        internal void SetGraphFont(TMP_FontAsset font)
        {
            foreach (var l in _graphLabels) if (l != null) l.font = font;
        }

        internal void ApplyTimingGraph(Settings s)
        {
            if (_graphRect == null) return;
            _graphRect.sizeDelta = new Vector2(s.TimingGraphWidth, s.TimingGraphHeight);
            // Placement is per-frame now (it can be mid-slide); snap it here so a settings
            // change shows immediately.
            ApplyGraphPlacement(s, snap: true);
            // Disabling the Image rather than zeroing its alpha: an off background then costs
            // no draw call at all, and the bars and zero line are unaffected.
            if (_graphBg != null) _graphBg.enabled = s.TimingGraphBackground;
            int want = Mathf.Clamp(s.TimingGraphBuckets, GraphMinBuckets, GraphMaxBuckets);
            _graphTickWidth = -1f;   // the width may have changed, and with it which labels fit
            if (_graphBars == null || _graphBars.Length != want + 2) BuildGraphBars(want);
            else RedrawTimingGraph();
        }

        /* Where the graph sits, blended between its play and results placements. The editor
           pins the blend to whichever placement it is editing so dragging never fights a
           slide that is still running. */
        private void ApplyGraphPlacement(Settings s, bool snap = false)
        {
            if (_graphRect == null) return;

            float want = GraphPreview ? (GraphPreviewResults ? 1f : 0f)
                : (s.TimingGraphResultsPos && _resultsShowing ? 1f : 0f);

            if (snap || GraphPreview) _graphBlend = want;
            else
            {
                float dur = Mathf.Max(0.01f, s.TimingGraphMoveTime);
                _graphBlend = Mathf.MoveTowards(_graphBlend, want, Time.unscaledDeltaTime / dur);
            }

            float b = Mathf.SmoothStep(0f, 1f, _graphBlend);
            var pos = Vector2.Lerp(new Vector2(s.TimingGraphX, s.TimingGraphY),
                                   new Vector2(s.TimingGraphResultsX, s.TimingGraphResultsY), b);
            float sc = Mathf.Lerp(Mathf.Clamp(s.TimingGraphScale, 0.25f, 4f),
                                  Mathf.Clamp(s.TimingGraphResultsScale, 0.25f, 4f), b);
            // LerpAngle so a 350°→10° move takes the short way round rather than spinning back.
            float rot = Mathf.LerpAngle(s.TimingGraphRotation, s.TimingGraphResultsRotation, b);

            _graphRect.anchorMin = _graphRect.anchorMax = pos;
            _graphRect.anchoredPosition = Vector2.zero;
            _graphRect.localScale = Vector3.one * sc;
            _graphRect.localRotation = Quaternion.Euler(0f, 0f, rot);
            // The numbers stay upright however the graph is turned.
            if (rot != _graphLabelRot)
            {
                _graphLabelRot = rot;
                var upright = Quaternion.Euler(0f, 0f, -rot);
                foreach (var l in _graphLabels) if (l != null) l.rectTransform.localRotation = upright;
            }
        }

        /* Per frame, but only flips active state. Deliberately NOT gated on pause or on any
           stat row being enabled — see the class comment: the results screen is the point. */
        private void UpdateTimingGraphVisibility(Settings s)
        {
            if (_graphCanvas == null) return;
            if (s.TimingGraphResultsPos || GraphPreview || _graphBlend > 0f)
                ApplyGraphPlacement(s);
            bool show = _editMode || GraphPreview
                || (s.ShowTimingGraph && s.ShowOverlay && inLevel
                    && !s.ActiveHideAllUI && !Settings.EditorSuppressed);
            if (_graphCanvas.activeSelf != show)
            {
                _graphCanvas.SetActive(show);
                RedrawTimingGraph();
            }
            UpdateOffsetOffer(show && s.TimingGraphSuggestOffset && !_editMode && !GraphPreview);
        }

        // ponytail: full rebucket every hit, O(hits) each — one plain pass over a float list, well
        // under a millisecond at 5k tiles. If a 50k-tile level ever stutters, keep running bucket
        // counts instead: the axis no longer moves, so a hit only ever adds one to one column.
        private void RedrawTimingGraph()
        {
            if (_graphBars == null || !_graphCanvas.activeSelf) return;   // redrawn when next shown
            int n = Offsets.Count;

            // Columns 1..buckets split -range..+range evenly; 0 and buckets+1 hold everything past.
            var win = Offsets.Windows;
            float range = win.Counted;
            int buckets = _graphBars.Length - 2;
            float width = 2f * range / buckets;
            PlaceGraphTicks(win, range, width);

            float flip = Offsets.Flip;
            int total = buckets + 2;
            if (_graphCounts == null || _graphCounts.Length != total) _graphCounts = new int[total];
            var counts = _graphCounts;
            Array.Clear(counts, 0, total);
            int max = 0;
            for (int i = 0; i < n; i++)
            {
                int b = Mathf.Clamp(1 + Mathf.FloorToInt((Offsets.RawMsAt(i) * flip + range) / width), 0, total - 1);
                if (++counts[b] > max) max = counts[b];
            }

            float h = _graphRect != null ? _graphRect.rect.height : 0f;
            for (int b = 0; b < total; b++)
            {
                var img = _graphBars[b];
                float centre = -range + (b - 0.5f) * width;   // the end columns land just past the range
                var col = Offsets.ColorAt(centre);
                // Empty columns stay visible as a dim stub in their own colour, so the axis
                // and its colours are always legible; filled ones scale to the tallest column.
                bool empty = counts[b] == 0;
                col.a *= empty ? 0.35f : 1f;
                img.color = col;
                float barH = empty || max == 0 ? GraphStubHeight
                    : Mathf.Max(GraphStubHeight, h * counts[b] / max);
                var r = img.rectTransform;
                r.sizeDelta = new Vector2(r.sizeDelta.x, barH);
            }
        }

        private int[] _graphCounts;
        internal int[] GraphCounts => _graphCounts;   // hits per column, end columns included (self-test)

        /* A line at each window's edge, its signed ms under the baseline, and a 0 under the centre. Only moved when the windows or the
           columns change, which during a run is never. A window the game has folded into the one
           outside it (pure perfect into perfect on a fast speed trial) gets no mark, and a number
           too close to the one outside it is left out. */
        private void PlaceGraphTicks(TimingWindows win, float range, float width)
        {
            if (width == _graphTickWidth && win.Same(_graphTickWin)) return;
            _graphTickWin = win;
            _graphTickWidth = width;

            int total = _graphBars.Length;
            float pxPerMs = _graphRect.sizeDelta.x / (total * width);
            float lastMs = float.MaxValue, lastLabelMs = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                float ms = k == 0 ? win.Counted : k == 1 ? win.Perfect : k == 2 ? win.Pure : win.XPerfect;
                bool tick = ms > 0f && ms < lastMs;
                bool label = tick && Mathf.Min(lastLabelMs - ms, ms) * pxPerMs >= GraphLabelGap;   // ms: room from the 0
                if (tick) lastMs = ms;
                if (label) lastLabelMs = ms;
                for (int side = 0; side < 2; side++)
                {
                    int i = k * 2 + side;
                    _graphTicks[i].enabled = tick;
                    _graphLabels[i].enabled = label;
                    if (!tick) continue;
                    float x = (1f + ((side == 0 ? -ms : ms) + range) / width) / total;
                    var tr = _graphTicks[i].rectTransform;
                    tr.anchorMin = new Vector2(x, 0f);
                    tr.anchorMax = new Vector2(x, 1f);
                    tr.anchoredPosition = Vector2.zero;
                    var lr = _graphLabels[i].rectTransform;
                    lr.anchorMin = lr.anchorMax = new Vector2(x, 0f);
                    lr.anchoredPosition = new Vector2(0f, -GraphLabelDrop);
                    if (label) _graphLabels[i].text = (side == 0 ? "-" : "+") + Mathf.RoundToInt(ms);
                }
            }
            var zr = _graphLabels[8].rectTransform;
            zr.anchorMin = zr.anchorMax = new Vector2(0.5f, 0f);
            zr.anchoredPosition = new Vector2(0f, -GraphLabelDrop);
        }
    }
}
