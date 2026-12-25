using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Topaz.UI
{
    // Full-screen edit overlay for dragging overlay / key-viewer elements (Locations tab).
    // Each visible element gets a handle tracking its screen rect; dragging rewrites the
    // element's normalized anchor in Settings (live) and snaps to screen edges / centers.
    // The floating "Done" pill fires the full OnSettingsChanged apply chain once.
    internal static class LocationEditor
    {
        /* The shell moved into GameUiEditor, which now hosts this as its "Overlay" layer —
           the two editors were the same canvas, dim, handle set, Done button and undo poller,
           and keeping both meant closing one to adjust the other. What stays here is what is
           genuinely this editor's: which overlay elements are draggable and what a drag writes.

           These entry points are kept so every existing caller and the Appearance-tab button
           still work; they open the merged editor on this layer. */
        public static bool IsActive => GameUiEditor.IsActive && GameUiEditor.CurrentLayer == GameUiEditor.Layer.Overlay;
        public static void Open() => GameUiEditor.OpenOverlay();
        public static void Close() => GameUiEditor.Close();
        public static void Toggle() { if (IsActive) Close(); else Open(); }

        // Wire every overlay target onto a handle from the merged editor's factory.
        internal static void AttachHandles(Func<string, Func<RectTransform>, LocHandle> factory)
        {
            foreach (var t in MakeTargets(UICore.Settings))
            {
                var h = factory(t.Name, t.Get);
                if (h == null) continue;
                h.BeginDragCapture = t.BeginDrag;
                h.DragBy = t.DragBy;
                h.CaptureUndo = t.CaptureUndo;
                h.LockX = t.LockX;
                h.ResetTarget = t.Reset;
                // Their own rects are anchors, not sizes; the key viewer's is its keys', and falling rain would stretch it.
                h.TightBounds = !t.Name.StartsWith("Key Viewer");
            }
        }

        // ── Targets ────────────────────────────────────────────────────────

        private class Target
        {
            public string Name;
            public Func<RectTransform> Get;
            public bool LockX;              // vertical-only elements (offset-driven, e.g. combo label)
            public Action BeginDrag;        // capture the start value
            public Action<Vector2> DragBy;  // apply a screen-pixel delta from drag start
            public Func<Action> CaptureUndo; // snapshot for undo, returns a restore closure
            public Action Reset;            // back to where a fresh install has it
        }

        private static void SetRectAnchor(RectTransform rt, Vector2 a)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = a;
        }

        // Standard target: position is a normalized screen anchor stored in Settings.
        private static Target AnchorTarget(
            string name, Func<RectTransform> get,
            Func<Vector2> getAnchor, Action<Vector2> setAnchor, Vector2 home)
        {
            Vector2 start = Vector2.zero;
            return new Target
            {
                Name = name,
                Get = get,
                BeginDrag = () => start = getAnchor(),
                DragBy = d =>
                {
                    var a = start + new Vector2(d.x / Screen.width, d.y / Screen.height);
                    a.x = Mathf.Clamp01(a.x);
                    a.y = Mathf.Clamp01(a.y);
                    setAnchor(a);
                },
                CaptureUndo = () => { var saved = getAnchor(); return () => setAnchor(saved); },
                Reset = () => setAnchor(home),
            };
        }

        private static List<Target> MakeTargets(Settings s)
        {
            float comboLabelStart = 0f;
            void SetComboLabel(float y)
            {
                s.ComboLabelY = y;
                var wrap = Overlay.Instance?.ComboLabelRect;
                if (wrap != null) wrap.anchoredPosition = new Vector2(0f, y * Mathf.Max(0.01f, s.ComboDisplaySize));
            }
            var list = new List<Target>
            {
                AnchorTarget("Left Panel",
                    () => Overlay.Instance?.LeftPanelRect,
                    () => new Vector2(s.StatusLeftX, s.StatusLeftY),
                    v => { s.StatusLeftX = v.x; s.StatusLeftY = v.y; SetRectAnchor(Overlay.Instance?.LeftPanelRect, v); }, new Vector2(0.005f, 0.99f)),
                AnchorTarget("Right Panel",
                    () => Overlay.Instance?.RightPanelRect,
                    () => new Vector2(s.StatusRightX, s.StatusRightY),
                    v => { s.StatusRightX = v.x; s.StatusRightY = v.y; SetRectAnchor(Overlay.Instance?.RightPanelRect, v); }, new Vector2(0.995f, 0.99f)),
                AnchorTarget("Combo",
                    () => Overlay.Instance?.ComboRect,
                    () => new Vector2(s.ComboDisplayX, s.ComboDisplayAnchorY),
                    v => { s.ComboDisplayX = v.x; s.ComboDisplayAnchorY = v.y; SetRectAnchor(Overlay.Instance?.ComboRect, v); }, new Vector2(0.5f, 0.85f)),

                // Combo label floats above the count via ComboLabelY (a px offset scaled by
                // ComboDisplaySize), not an anchor — drag maps to that offset, X locked.
                new Target
                {
                    Name = "Combo Label",
                    Get = () => Overlay.Instance?.ComboLabelRect,
                    LockX = true,
                    BeginDrag = () => comboLabelStart = s.ComboLabelY,
                    DragBy = d =>
                    {
                        float scale = Mathf.Max(0.01f, s.ComboDisplaySize);
                        float canvasDeltaY = d.y / GameUiEditor.EditorCanvasScale;
                        SetComboLabel(Mathf.Clamp(comboLabelStart + canvasDeltaY / scale, -100f, 200f));
                    },
                    CaptureUndo = () => { float saved = s.ComboLabelY; return () => SetComboLabel(saved); },
                    Reset = () => SetComboLabel(75f),
                },

                AnchorTarget("Judgements",
                    () => Overlay.Instance?.JudgementsRect,
                    () => new Vector2(s.JudgementsX, s.JudgementsAnchorY),
                    v => { s.JudgementsX = v.x; s.JudgementsAnchorY = v.y; SetRectAnchor(Overlay.Instance?.JudgementsRect, v); }, new Vector2(0.5f, 0f)),
                AnchorTarget("Timing Scale",
                    () => Overlay.Instance?.TimingScaleRect,
                    () => new Vector2(s.TimingScaleX, s.TimingScaleAnchorY),
                    v => { s.TimingScaleX = v.x; s.TimingScaleAnchorY = v.y; SetRectAnchor(Overlay.Instance?.TimingScaleRect, v); }, new Vector2(0.5f, 0.12f)),
                AnchorTarget("Attempts",
                    () => Overlay.Instance?.AttemptsRect,
                    () => new Vector2(s.AttemptsX, s.AttemptsY),
                    v => { s.AttemptsX = v.x; s.AttemptsY = v.y; SetRectAnchor(Overlay.Instance?.AttemptsRect, v); }, new Vector2(0.77f, 0.05f)),
                AnchorTarget("Key Viewer (Hand)",
                    () => KeyViewer.Instance?.HandPanel,
                    () => s.Hand != null ? new Vector2(s.Hand.X, s.Hand.Y) : Vector2.zero,
                    v => { if (s.Hand == null) return; s.Hand.X = v.x; s.Hand.Y = v.y; SetRectAnchor(KeyViewer.Instance?.HandPanel, v); }, new Vector2(0.01f, 0.01f)),
                AnchorTarget("Key Viewer (Foot)",
                    () => KeyViewer.Instance?.FootPanel,
                    () => s.Foot != null ? new Vector2(s.Foot.X, s.Foot.Y) : Vector2.zero,
                    v => { if (s.Foot == null) return; s.Foot.X = v.x; s.Foot.Y = v.y; SetRectAnchor(KeyViewer.Instance?.FootPanel, v); }, new Vector2(0.01f, 0.01f)),
            };
            return list;
        }

    }

    // One draggable handle: a thin outline, its name in a tag outside it while hovered or
    // selected, and grips while selected. Tracks its target's screen rect each frame (expanded
    // to a grabbable minimum), hides while the target is hidden/empty, and converts drags into
    // normalized-anchor writes with edge/center snapping. Optional extras (GameUiEditor):
    // corner-grip / scroll-wheel scaling, right-click reset, dimmed inactive-target handles.
    internal class LocHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        // The element EditorPanel's fields edit, and the one under the pointer.
        internal static LocHandle Selected, Hovered;

        public string Label;             // an English key
        public bool Shown { get; private set; }   // false while its element is hidden or empty
        public RoundedRectGraphic Outline;
        public Func<RectTransform> GetTarget;
        public Action BeginDragCapture;
        public Action<Vector2> DragBy;   // screen-pixel delta from drag start
        public Func<float> GetScale;     // current scale, with SetScale enables scaling
        public Func<float> GetRotation;  // current rotation in degrees, with SetRotation enables it
        public Action<float> SetRotation; // absolute write (callee clamps/wraps)
        public Action<float> SetScale;   // absolute scale write (callee clamps)
        public Action ResetTarget;       // right-click, null = no reset
        public Func<Action> CaptureUndo; // snapshot current state, returns a restore closure (null = not undoable)
        public bool ShowInactive;        // keep a dimmed handle when the target is inactive
        public bool TightBounds;         // size to visible child Graphics, not the target rect
        public bool LockX;
        public Canvas EditorCanvas;
        public CanvasGroup Group;

        private RectTransform _rt;
        private bool _dragging;
        private Vector2 _screenStart;
        private readonly Vector3[] _corners = new Vector3[4];
        private Vector2 _min, _max, _minStart, _maxStart;   // the element's box in screen pixels, now and where a drag began

        private const float SnapPx = 14f;       // canvas units; scaled to screen px below
        private const float MarginFrac = 0.01f; // inset snap line per axis, matches default 0.01 anchors
        private const float MinW = 56f;      // grabbable minimum, canvas units
        private const float MinH = 30f;
        private const float Room = 6f;       // between the content and its outline

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _rt.anchorMin = _rt.anchorMax = Vector2.zero; // bottom-left of editor canvas
            _rt.pivot = Vector2.zero;
        }

        private void LateUpdate()
        {
            var target = GetTarget?.Invoke();
            bool active = target != null && target.gameObject.activeInHierarchy;
            bool show = Shown = target != null && (active ? HasContent(target) : ShowInactive);
            // Visibility via CanvasGroup, not SetActive — a disabled GameObject would stop
            // receiving LateUpdate and never come back.
            Group.alpha = show ? (active ? 1f : 0.45f) : 0f;
            Group.blocksRaycasts = show;
            Group.interactable = show;
            if (!show) return;
            if (Selected == this && !_dragging) NudgeKeys();
            if (Hovered == this) Wheel();

            // SSO canvases share the screen-pixel world space; both canvases use the same
            // scaler config so a single scaleFactor converts to editor-canvas units.
            if (!(TightBounds && active && TryTightCorners(target)))
                target.GetWorldCorners(_corners);
            float sf = EditorCanvas.scaleFactor;
            // All four: a turned element's first and third corner no longer span it.
            _min = Vector2.Min(Vector2.Min(_corners[0], _corners[1]), Vector2.Min(_corners[2], _corners[3]));
            _max = Vector2.Max(Vector2.Max(_corners[0], _corners[1]), Vector2.Max(_corners[2], _corners[3]));
            Vector2 room = new Vector2(Room, Room), min = _min / sf - room, max = _max / sf + room;
            Vector2 size = max - min;
            if (size.x < MinW) { float d = (MinW - size.x) * 0.5f; min.x -= d; size.x = MinW; }
            if (size.y < MinH) { float d = (MinH - size.y) * 0.5f; min.y -= d; size.y = MinH; }
            _rt.anchoredPosition = min;
            _rt.sizeDelta = size;

            Dress(min, size);
        }

        private RectTransform _tag, _knob, _stem;
        private RoundedRectGraphic _tagBg;
        private TMPro.TextMeshProUGUI _tagText;
        private readonly List<GameObject> _grips = new List<GameObject>();

        private static readonly Color RestLine = new Color(1f, 1f, 1f, 0.35f), HoverLine = new Color(1f, 1f, 1f, 0.8f),
            InkDark = new Color32(0x1C, 0x1C, 0x1C, 0xFF),
            Note = new Color32(0x32, 0x32, 0x32, 0xFF), NoteEdge = new Color32(0x3A, 0x3A, 0x3A, 0xFF);   // Celestine's hover note
        private const float TagH = 28f, TagGap = 7f, KnobOut = 24f;

        // The look for this frame's state. `min` and `size` are the handle's box in editor-canvas units.
        private void Dress(Vector2 min, Vector2 size)
        {
            bool selected = Selected == this, hovered = Hovered == this || _dragging;
            Outline.BorderColor = selected ? Theme.Accent : hovered ? HoverLine : RestLine;
            Outline.BorderWidth = selected ? 2f : 1f;
            Outline.color = new Color(1f, 1f, 1f, hovered && !selected ? 0.05f : 0f);

            Vector2 screen = ((RectTransform)EditorCanvas.transform).rect.size;
            bool named = selected || hovered;
            bool tagAbove = min.y + size.y + TagGap + TagH <= screen.y;
            if (named && _tag == null) MakeTag();
            if (_tag != null && _tag.gameObject.activeSelf != named) _tag.gameObject.SetActive(named);
            if (named)
            {
                _tagBg.color = selected ? Theme.Accent : Note;
                _tagBg.BorderWidth = selected ? 0f : 1f;
                _tagText.color = selected ? Ink(Theme.Accent) : Theme.Text;
                float w = _tagText.preferredWidth + 20f;
                _tag.sizeDelta = new Vector2(w, TagH);
                // Above the box, else under it, else inside its top: never off the screen.
                float y = tagAbove ? size.y + TagGap : min.y - TagGap - TagH >= 0f ? -TagGap - TagH : size.y - TagGap - TagH;
                _tag.anchoredPosition = new Vector2(Mathf.Clamp(0f, 4f - min.x, Mathf.Max(4f - min.x, screen.x - 4f - w - min.x)), y);
            }

            if (selected && !_gripsMade && (SetScale != null || SetRotation != null)) MakeGrips();
            foreach (var g in _grips) if (g.activeSelf != selected) g.SetActive(selected);
            if (!selected || _knob == null) return;
            // Under the box, above it where the screen ends, and past the tag when that is on the same side.
            bool under = min.y >= KnobOut + 12f;
            float reach = KnobOut + (under != tagAbove ? TagH + TagGap : 0f), edge = under ? 0f : 1f, way = under ? -1f : 1f;
            _knob.anchorMin = _knob.anchorMax = _stem.anchorMin = _stem.anchorMax = new Vector2(0.5f, edge);
            _knob.anchoredPosition = new Vector2(0f, way * reach);
            _stem.pivot = new Vector2(0.5f, 1f - edge);
            _stem.sizeDelta = new Vector2(1.5f, reach);
        }

        // Dark or light text, whichever reads on the accent.
        private static Color Ink(Color on) => 0.3f * on.r + 0.59f * on.g + 0.11f * on.b > 0.5f ? (Color)InkDark : Color.white;

        private void MakeTag()
        {
            var go = UIBuilder.Rect("Tag", transform);
            _tag = (RectTransform)go.transform;
            _tag.anchorMin = _tag.anchorMax = _tag.pivot = Vector2.zero;
            _tagBg = go.AddComponent<RoundedRectGraphic>();
            _tagBg.Radius = 3f;
            _tagBg.AAFringe = 0.5f;
            _tagBg.BorderColor = NoteEdge;
            _tagBg.raycastTarget = false;
            _tagText = UIBuilder.Label(go.transform, Loc.T(Label), 12, TextAnchor.MiddleCenter, Theme.Text);
        }

        // Handle center in screen pixels (SSO canvas world units are screen px).
        internal Vector2 ScreenCenter()
        {
            float sf = EditorCanvas != null ? EditorCanvas.scaleFactor : 1f;
            return (Vector2)_rt.position + _rt.sizeDelta * (0.5f * sf);
        }

        // Photoshop-style corner grips: drag toward/away from the handle center to
        // scale. Children with their own drag handlers, so grip drags don't bubble
        // into the move-drag on this handle.
        private bool _gripsMade;

        private void MakeGrips()
        {
            _gripsMade = true;

            // Round and apart from the box, the convention every drawing tool uses, so it can never be
            // confused with the square corner scale grips. Dress places it.
            if (SetRotation != null && GetRotation != null)
            {
                _stem = (RectTransform)Grip("Stem", 0f).transform;
                var line = _stem.GetComponent<RoundedRectGraphic>();
                line.BorderWidth = 0f;
                line.color = Theme.Accent;
                line.raycastTarget = false;
                var knob = Grip("RotateGrip", 7f);
                knob.AddComponent<RotateGrip>().Owner = this;
                _knob = (RectTransform)knob.transform;
                _knob.sizeDelta = new Vector2(14f, 14f);
            }

            if (SetScale == null) return;
            foreach (var c in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var go = Grip("Grip", 1f);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = c;
                rt.sizeDelta = new Vector2(11f, 11f);
                go.AddComponent<ScaleGrip>().Owner = this;
            }
        }

        // White, edged in the accent, and under the tag: the knob's line can pass it.
        private GameObject Grip(string name, float radius)
        {
            var go = UIBuilder.Rect(name, transform);
            var g = go.AddComponent<RoundedRectGraphic>();
            g.Radius = radius;
            g.AAFringe = 0.5f;
            g.BorderWidth = 2f;
            g.BorderColor = Theme.Accent;
            g.color = Color.white;
            _grips.Add(go);
            if (_tag != null) _tag.SetAsLastSibling();
            return go;
        }

        // Union of the visible child Graphics' rects, for targets whose own rect has dead
        // space (the error meter wrapper extends below its content). Writes _corners[0]/[2]
        // and reports whether it found anything to measure.
        private static readonly Vector3[] _tightTmp = new Vector3[4];

        private bool TryTightCorners(RectTransform target)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            bool any = false;
            foreach (var g in target.GetComponentsInChildren<Graphic>(false))
            {
                if (!g.isActiveAndEnabled || g.color.a < 0.05f) continue;
                g.rectTransform.GetWorldCorners(_tightTmp);
                foreach (Vector2 c in _tightTmp) { min = Vector2.Min(min, c); max = Vector2.Max(max, c); }
                any = true;
            }
            if (!any) return false;
            _corners[0] = _corners[1] = min;
            _corners[2] = _corners[3] = max;
            return true;
        }

        // An empty container still has padding-driven size, so only offer a handle when
        // something inside is visible (a target drawing its own Graphic counts). The death
        // % text carries inactive aux labels that hid its handle when the message showed.
        private static bool HasContent(RectTransform target)
        {
            var g = target.GetComponent<Graphic>();
            if (g != null && g.enabled) return true;
            if (target.childCount == 0) return true;
            for (int i = 0; i < target.childCount; i++)
                if (target.GetChild(i).gameObject.activeSelf) return true;
            return false;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var target = GetTarget?.Invoke();
            if (target == null || e.button != PointerEventData.InputButton.Left) return;
            _dragging = true;
            _screenStart = e.position;
            _minStart = _min;
            _maxStart = _max;
            EditorUndo.Capture(this);
            BeginDragCapture?.Invoke();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            Vector2 delta = e.position - _screenStart; // screen px

            // Hold Shift to lock the drag to its dominant axis (1-D move). LockX is a
            // permanent vertical-only constraint for certain targets (e.g. combo label).
            bool lockX = LockX;
            bool lockY = false;
            if (!LockX && ShiftHeld())
            {
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) lockY = true;
                else lockX = true;
            }
            if (lockX) delta.x = 0f;
            if (lockY) delta.y = 0f;

            float sf = EditorCanvas.scaleFactor;
            float snap = SnapPx * sf;

            // Snap the element's would-be screen rect per axis: edge flush to the screen
            // edge, edge to the 1%-inset margin line (the default anchor positions), or
            // center to the screen center.
            if (!lockX)
                delta.x += AxisSnap(_minStart.x + delta.x, _maxStart.x + delta.x,
                    Screen.width, snap, Screen.width * MarginFrac);
            if (!lockY)
                delta.y += AxisSnap(_minStart.y + delta.y, _maxStart.y + delta.y,
                    Screen.height, snap, Screen.height * MarginFrac);

            DragBy?.Invoke(delta);
        }

        internal static bool ShiftHeld() => PrismLib.UI.Toolkit.InputGate.Exempt(() =>
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        // Returns the adjustment that aligns the rect [lo..hi] with its nearest snap line
        // on one screen axis, or 0 when none is within `snap`.
        private static float AxisSnap(float lo, float hi, float size, float snap, float margin)
        {
            float best = float.MaxValue, adj = 0f;
            Consider(-lo, ref best, ref adj);                          // lo edge → 0
            Consider(margin - lo, ref best, ref adj);                  // lo edge → inset line
            Consider(size - hi, ref best, ref adj);                    // hi edge → size
            Consider(size - margin - hi, ref best, ref adj);           // hi edge → inset line
            Consider(size * 0.5f - (lo + hi) * 0.5f, ref best, ref adj); // center → center
            return best <= snap ? adj : 0f;
        }

        private static void Consider(float candidate, ref float best, ref float adj)
        {
            float d = Mathf.Abs(candidate);
            if (d < best) { best = d; adj = candidate; }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            // Push through the full apply chain once per drop (per-frame would also run
            // KeyLimiter etc. needlessly).
            UICore.OnSettingsChanged?.Invoke();
        }

        // Read here, not sent by uGUI: the gate keeps the wheel from that too.
        private void Wheel()
        {
            if (SetScale == null || GetScale == null || OverCard) return;
            float y = PrismLib.UI.Toolkit.InputGate.Exempt(() => Input.mouseScrollDelta.y);
            if (Mathf.Approximately(y, 0f)) return;
            EditorUndo.Capture(this);
            SetScale(GetScale() * (1f + 0.1f * Mathf.Sign(y)));
        }

        /* Clicks pass the shut gate for a handle under the pointer, and from a press on one until the button
           is let go, wherever the drag goes: a grip or the knob can leave the handle. MainClass registers it. */
        private static bool _pressed;

        internal static bool PointerTaken()
        {
            if (_pressed)
                _pressed = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1);
            return _pressed || Hovered != null && !OverCard;
        }

        private static bool OverCard => PrismLib.UI.Toolkit.Ui.PointerOverWindow(Input.mousePosition);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) ResetNow();
        }

        public void OnPointerDown(PointerEventData e)
        {
            EditorPanel.Commit();   // a half-typed value belongs to the element it was typed for
            Selected = this;
            _pressed = true;
        }

        public void OnPointerEnter(PointerEventData e) => Hovered = this;
        public void OnPointerExit(PointerEventData e) { if (Hovered == this) Hovered = null; }

        // ── From the panel ─────────────────────────────────────────────────

        /// The element's middle as a percentage of the screen, from its bottom left.
        internal Vector2 Middle
        {
            get { var c = ScreenCenter(); return new Vector2(c.x / Screen.width * 100f, c.y / Screen.height * 100f); }
        }

        internal void MoveTo(Vector2 middle)
        {
            var d = middle - Middle;
            BeginDragCapture?.Invoke();
            DragBy?.Invoke(new Vector2(LockX ? 0f : d.x * Screen.width / 100f, d.y * Screen.height / 100f));
        }

        /* Arrow keys move the picked element one screen pixel a press; held, the step repeats after
           a pause. A hold is one undo step, recorded by its press, and its repeats skip the full
           apply chain until the key is let go, as a drag's moves do. */
        private const float RepeatDelay = 0.4f, RepeatEvery = 0.05f;
        private static float _repeatAt;
        private static bool _held;

        private void NudgeKeys()
        {
            if (Facet.Input.TextFocused) { EndHold(); return; }   // the arrows belong to the value being typed
            Vector2 down = default, held = default;
            PrismLib.UI.Toolkit.InputGate.Exempt(() => { down = Arrows(Input.GetKeyDown); held = Arrows(Input.GetKey); });
            if (down != Vector2.zero)
            {
                EndHold();
                Nudge(down);
                _repeatAt = Time.unscaledTime + RepeatDelay;
            }
            else if (held == Vector2.zero) EndHold();
            else if (Time.unscaledTime >= _repeatAt)
            {
                _repeatAt = Time.unscaledTime + RepeatEvery;
                HoldStep(held);
            }
        }

        private static Vector2 Arrows(Func<KeyCode, bool> read) => new Vector2(
            (read(KeyCode.RightArrow) ? 1f : 0f) - (read(KeyCode.LeftArrow) ? 1f : 0f),
            (read(KeyCode.UpArrow) ? 1f : 0f) - (read(KeyCode.DownArrow) ? 1f : 0f));

        /// A repeat of the press before it: the same move, inside that press's undo step.
        internal void HoldStep(Vector2 px) { if (Step(px)) _held = true; }

        /// Ends a hold: its repeats go through the full apply chain once.
        internal static void EndHold()
        {
            if (!_held) return;
            _held = false;
            UICore.OnSettingsChanged?.Invoke();
        }

        /* With "Block game inputs while menu is open" off the game keeps its input, and an arrow would also
           walk the level-select planet. GameUiEditor holds the gate with this while an element is picked and
           an arrow is down or just released. */
        private static int _arrowFrame = -1;
        private static bool _arrowHeld;

        internal static bool ArrowsTaken()
        {
            if (Selected == null || Facet.Input.TextFocused) return false;
            if (_arrowFrame != Time.frameCount)
            {
                _arrowFrame = Time.frameCount;
                _arrowHeld = PrismLib.UI.Toolkit.InputGate.Exempt(() => AnyArrow(Input.GetKey) || AnyArrow(Input.GetKeyUp));
            }
            return _arrowHeld;
        }

        private static bool AnyArrow(Func<KeyCode, bool> read) =>
            read(KeyCode.LeftArrow) || read(KeyCode.RightArrow) || read(KeyCode.UpArrow) || read(KeyCode.DownArrow);

        /// Moves the element by screen pixels, as one undo step.
        internal void Nudge(Vector2 px)
        {
            if (LockX) px.x = 0f;
            if (px == Vector2.zero || DragBy == null) return;
            Edit(() => Step(px));
        }

        private bool Step(Vector2 px)
        {
            if (LockX) px.x = 0f;
            if (px == Vector2.zero || DragBy == null) return false;
            BeginDragCapture?.Invoke();
            DragBy(px);
            return true;
        }

        internal void ResetNow() { if (ResetTarget != null) Edit(ResetTarget); }

        /// One whole change: its own undo step, then the full apply chain.
        internal void Edit(Action change)
        {
            EditorUndo.Capture(this);
            change();
            UICore.OnSettingsChanged?.Invoke();
        }
    }

    // Corner grip on a LocHandle: dragging scales the target around the handle center
    // (uniform, the ratio of the pointer's current to initial distance from center).
    internal class ScaleGrip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public LocHandle Owner;

        private bool _scaling;
        private Vector2 _center;
        private float _startDist;
        private float _startScale;

        public void OnBeginDrag(PointerEventData e)
        {
            if (Owner == null || Owner.GetScale == null || Owner.SetScale == null ||
                e.button != PointerEventData.InputButton.Left) return;
            _center = Owner.ScreenCenter();
            _startDist = (e.position - _center).magnitude;
            if (_startDist < 2f) return;
            EditorUndo.Capture(Owner);
            _startScale = Owner.GetScale();
            _scaling = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_scaling) return;
            float f = (e.position - _center).magnitude / _startDist;
            Owner.SetScale(_startScale * f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_scaling) return;
            _scaling = false;
            UICore.OnSettingsChanged?.Invoke();
        }
    }

    /* Rotation knob on a LocHandle: dragging swings the target around the handle centre by
       the angle the pointer sweeps. Absolute from the gesture's start angle rather than
       incremental per frame, so a fast drag cannot accumulate drift. Shift snaps to 15°. */
    internal class RotateGrip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public LocHandle Owner;

        private bool _rotating;
        private Vector2 _center;
        private float _startPointerAngle;
        private float _startRotation;

        public void OnBeginDrag(PointerEventData e)
        {
            if (Owner == null || Owner.GetRotation == null || Owner.SetRotation == null ||
                e.button != PointerEventData.InputButton.Left) return;
            _center = Owner.ScreenCenter();
            var v = e.position - _center;
            if (v.sqrMagnitude < 4f) return;      // too close to the centre to read an angle
            _startPointerAngle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            EditorUndo.Capture(Owner);
            _startRotation = Owner.GetRotation();
            _rotating = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_rotating) return;
            var v = e.position - _center;
            if (v.sqrMagnitude < 4f) return;
            float now = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            // Screen Y is up and rotation reads clockwise, hence the negated sweep.
            float value = _startRotation - (now - _startPointerAngle);
            if (LocHandle.ShiftHeld())
                value = Mathf.Round(value / 15f) * 15f;
            Owner.SetRotation(value);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_rotating) return;
            _rotating = false;
            UICore.OnSettingsChanged?.Invoke();
        }
    }

    /* Every handle gesture is one step in the history the menus share, whose Ctrl/Cmd+Z the host polls
       while the panel is open. Undoing takes the same snapshot of the state it leaves, for the redo. */
    internal static class EditorUndo
    {
        public static void Capture(LocHandle h)
        {
            var capture = h?.CaptureUndo;
            var before = capture?.Invoke();
            if (before == null) return;
            Action after = null;
            Facet.History.Record(h.Label, null,
                () => { after = capture(); before(); UICore.OnSettingsChanged?.Invoke(); },
                () => { after?.Invoke(); UICore.OnSettingsChanged?.Invoke(); },
                Loc.T);
        }
    }
}
