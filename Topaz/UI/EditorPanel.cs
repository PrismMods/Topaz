using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Topaz.UI
{
    /* The card beside GameUiEditor's handles: the layers, every element of the open layer (so one that
       overlaps another, or sits off the screen, can still be picked) and the picked one's exact place.
       Apart from the editor, which MainClass also closes where no Facet is loaded.
       Measures are Celestine's: controls 31 high with text of 13, rows 34 high and 2 apart. */
    internal static class EditorPanel
    {
        private const float Width = 300f, ListHeight = 360f;   // ten rows
        // Fills stand Edge inside the card, and all text on the left starts Inset further in.
        private const float Edge = 10f, Inset = 10f, ControlHeight = 31f, RowHeight = 34f, Gap = 2f;
        private const float In = 0.22f, Out = 0.16f, Rise = 0.04f;   // Celestine's window motion

        private static Facet.Surface _surface, _leaving;   // _leaving: closed, still fading out
        private static VisualElement _card, _list;
        private static Label _offNote;   // under the list while an element in it is switched off
        private const string OffHelp = "Switched off in Topaz's settings. Turn it on there to move it.";
        // The card's corner in panel points, kept for the session once the player has moved it.
        private static Vector2? _at;
        private static readonly List<Row> _rows = new List<Row>();

        private sealed class Row
        {
            public LocHandle Handle;
            public Button Button;
            public Label Name, Note;
            public bool? Shown, Selected;
        }

        private static readonly Facet.Look Quiet = new Facet.Look
        {
            Text = Facet.Role.TextMuted, HoverText = Facet.Role.Text, HoverBg = Facet.Role.Row,
            SelectedBg = Facet.Role.RowHover, SelectedText = Facet.Role.Text, FocusBorder = Facet.Role.Focus,
        };
        private static readonly Facet.Look Entry = new Facet.Look
        {
            Text = Facet.Role.Text, HoverBg = Facet.Role.Row, SelectedBg = Facet.Role.RowHover, FocusBorder = Facet.Role.Focus,
            DisabledOpacity = 1f,   // an element that is off is told by its grey name
        };

        internal static void Open()
        {
            Leave();
            var host = Menu.TopazMenu.Shell.Adapter.Host;   // the menu's host, so the card wears its theme and fonts
            _surface = new Facet.Surface(host, "topaz.positions", Facet.Layer.Window);
            if (_surface.Root == null) return;
            PrismLib.UI.Toolkit.FocusRing.PointerBlurs(_surface.Root);   // a click leaves no outline; Tab still shows one
            // The wheel scales a handle and Shift locks a drag, so the game's input stays open. Escape hides the card:
            // that ends the editor, and the game must not open its pause menu on the same press.
            _surface.BlocksGameInput = false;
            _surface.Hidden += () => { Facet.Input.HoldThisFrame(); GameUiEditor.Close(); };

            _card = Facet.Ui.Card(_surface.Root);
            _card.name = "positions-card";
            Facet.Paint.Look(_card, new Facet.Look { Bg = Facet.Role.Panel, Border = Facet.Role.Line });
            _card.style.position = Position.Absolute;
            _card.style.width = Width;
            _card.style.transformOrigin = new TransformOrigin(0f, 0f);
            float scale = Menu.TopazMenu.Shell.Adapter.Scale;
            _card.style.scale = new Scale(new Vector3(scale, scale, 1f));
            Facet.Ui.SetRadius(_card, 6f);
            Facet.Ui.SetPadding(_card, Edge);
            Facet.Events.On(_card, (GeometryChangedEvent _) => Place());
            Facet.Events.On(_surface.Root, (GeometryChangedEvent _) => Place());

            Header();
            Layers();
            _list = Facet.Ui.Scroll(_card);
            _list.style.flexGrow = 0f;
            _list.style.maxHeight = ListHeight;
            // In sight, not only a tooltip: a row that is off takes no pointer, so its own tooltip may never show.
            _offNote = Small("Greyed-out elements are switched off in Topaz's settings. Turn them on there to move them.");
            _offNote.style.display = DisplayStyle.None;
            Fields();
            Hint();
            Rebuild();
            Facet.Ui.Every(_card, 50, Sync);
            Move(_surface, _card, true);
        }

        internal static void Close()
        {
            var s = _surface;
            var card = _card;
            _surface = null;
            _card = _list = null;
            _offNote = null;
            _rows.Clear();
            if (s == null) return;
            s.Visible = false;
            _leaving = s;
            Move(s, card, false);
        }

        // Up into place as it fades in, back down as it goes. Like the Prism windows' (SuiteMotion, internal there).
        private static void Move(Facet.Surface s, VisualElement card, bool show)
        {
            var root = s.Root;
            int ms = Mathf.RoundToInt((show ? In : Out) * 1000f * Facet.Anim.Speed);
            if (ms <= 0 || root?.panel == null) { if (!show) Leave(); return; }
            root.style.display = DisplayStyle.Flex;   // a hidden surface is off already
            Func<bool> current = () => (show ? _surface : _leaving) == s;
            Action<VisualElement, float> at = (e, t) =>
            {
                if (!current()) return;   // closed while still opening
                float k = show ? Facet.Anim.Ease(t) : (1f - t) * (1f - t) * (1f - t), h = root.layout.height;
                e.style.opacity = k;
                card.style.translate = new Translate(0f, float.IsNaN(h) ? 0f : (1f - k) * h * Rise);
            };
            at(root, 0f);
            // From the next frame: the one that builds the card is a long one.
            root.schedule.Execute(() =>
            {
                if (!current()) return;
                var move = root.experimental.animation.Start(0f, 1f, ms, at);
                if (!show) move.OnCompleted(() => { if (current()) Leave(); });
            });
        }

        private static void Leave()
        {
            var s = _leaving;
            _leaving = null;
            s?.Dispose();
        }

        /// Ends typing in a field, which writes its value to the element still picked.
        internal static void Commit()
            => (_surface?.Root?.panel?.focusController?.focusedElement as VisualElement)?.Blur();

        // ── Parts ──────────────────────────────────────────────────────────

        private static void Header()
        {
            var head = Facet.Ui.Row(_card);
            head.style.marginBottom = Edge;
            var title = Facet.Ui.Text(head, "Edit Positions", 16f);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.flexGrow = 1f;
            title.style.height = ControlHeight;
            title.style.paddingLeft = Inset;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            Facet.Words.Tip(title, "Drag to move (Shift: 1 axis)  ·  Arrow keys: 1 px  ·  Grips / scroll to scale  ·  Knob to rotate (Shift: 15°)  ·  Right-click reset  ·  Ctrl/⌘+Z undo");

            // The title is the card's grip. Places are read on the root: the title moves with the card.
            bool held = false;
            Vector2 grabbed = Vector2.zero, from = Vector2.zero;
            Facet.Ui.Pointer(title,
                (p, b) => { held = b == 0; grabbed = title.ChangeCoordinatesTo(_surface.Root, p); from = _at ?? Vector2.zero; },
                p => { if (held) { _at = from + title.ChangeCoordinatesTo(_surface.Root, p) - grabbed; Place(); } },
                (p, b) => held = false);

            var tools = Facet.Controls.Toolbar(head);
            tools.UndoRedo();
            var icons = new[] { Menu.Icons.Undo, Menu.Icons.Redo };
            var arrows = tools.Root.Query<Button>().ToList();
            for (int i = 0; i < arrows.Count; i++)
            {
                var b = arrows[i];
                b.text = "";
                b.style.width = b.style.height = ControlHeight;
                b.style.marginLeft = 0f;
                b.style.backgroundImage = icons[i];
                b.style.backgroundSize = new BackgroundSize(16f, 16f);
                b.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
                Facet.Paint.Tint(b, Facet.Role.Text);
            }
            var items = tools.Root[0];
            items.style.paddingLeft = 0f;
            items.style.paddingRight = 6f;

            var done = Facet.Ui.Btn(head, "Done", GameUiEditor.Close);
            done.name = "positions-done";
            Facet.Paint.Look(done, Facet.Theme.For(done).Looks.AccentButton);
            Control(done, 12f);
        }

        private static void Control(Button b, float pad)
        {
            b.style.height = ControlHeight;
            b.style.fontSize = 13f;
            b.style.marginRight = 0f;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.style.paddingTop = b.style.paddingBottom = 0f;
            b.style.paddingLeft = b.style.paddingRight = pad;
        }

        private static void Layers()
        {
            var bar = Facet.Controls.Chips(_card, Facet.Bind.To(() => GameUiEditor.CurrentLayer, GameUiEditor.SwitchLayer),
                new[] { GameUiEditor.Layer.GameUi, GameUiEditor.Layer.Overlay, GameUiEditor.Layer.Results },
                l => l == GameUiEditor.Layer.GameUi ? "Game UI" : l.ToString()).Root;
            bar.name = "positions-layers";
            bar.style.marginBottom = Edge;
            foreach (var b in bar.Query<Button>().ToList())
            {
                Facet.Paint.Look(b, Quiet);
                Control(b, Inset - 1f);   // its border is the last unit
            }
        }

        private static void Fields()
        {
            var line = Facet.Ui.Box(_card);
            line.style.height = 1f;
            line.style.marginTop = Edge - Gap;   // the last row keeps its Gap
            line.style.marginBottom = Edge;
            line.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);

            // The element's middle, as a share of the screen from its bottom left: 50 and 50 is dead centre.
            const string where = "Where the element's middle is, as a share of the screen. 50% and 50% is the centre.";
            Number("Horizontal", "0.0'%'", 0f, 100f, 0.1f, h => h.Middle.x, (h, v) => h.MoveTo(new Vector2(v, h.Middle.y)), h => !h.LockX, null, where);
            Number("Vertical", "0.0'%'", 0f, 100f, 0.1f, h => h.Middle.y, (h, v) => h.MoveTo(new Vector2(h.Middle.x, v)), null, null, where);
            Number("Size", "0.00", 0.25f, 4f, 0.01f, h => h.GetScale(), (h, v) => h.SetScale(v), null, h => h.GetScale != null && h.SetScale != null);
            Number("Rotation", "0'°'", 0f, 360f, 1f, h => h.GetRotation(), (h, v) => h.SetRotation(v), null, h => h.GetRotation != null && h.SetRotation != null);

            var foot = Facet.Ui.Row(_card);
            foot.style.justifyContent = Justify.FlexEnd;
            foot.style.marginTop = Edge - Gap;
            var reset = Facet.Ui.Btn(foot, "Reset this element", () => LocHandle.Selected?.ResetNow());
            reset.name = "positions-reset";
            Control(reset, 12f);
        }

        // The gestures in sight at the card's foot; the title's tooltip keeps the full list.
        private static void Hint()
        {
            // One gesture pair a line: the card is too narrow for more, and a wrapped line splits "1 px".
            Small("Drag to move · Shift: one direction").style.marginTop = Edge;
            Small("Arrow keys: 1 px · Scroll to resize");
            Small("Knob to rotate · Right-click to reset");
        }

        // Small muted text that starts where the card's other text does and wraps inside it.
        private static Label Small(string text)
        {
            var t = Facet.Ui.Muted(_card, text);
            t.style.fontSize = 11f;
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.paddingLeft = t.style.paddingRight = Inset;
            return t;
        }

        /* A value of the picked element, dragged along its row or typed at the row's end: the same slider row as the
           menu's and the shared layout editor's. EditorUndo records it, like a drag, so the row itself does not. */
        private static void Number(string label, string format, float min, float max, float step, Func<LocHandle, float> get,
                                   Action<LocHandle, float> set, Func<LocHandle, bool> enabled = null,
                                   Func<LocHandle, bool> visible = null, string tip = null)
        {
            // The handles go before the card has faded out: until then it keeps what it last showed.
            float last = 0f;
            bool on = true, seen = true;
            var row = Facet.Controls.Slider(_card, label, Facet.Bind.To(
                () => { var h = LocHandle.Selected; return _surface == null ? last : last = h != null && (visible == null || visible(h)) ? get(h) : 0f; },
                v => { var h = LocHandle.Selected; if (h != null) h.Edit(() => set(h, v)); }),
                o =>
                {
                    o.Id = "positions-" + label;
                    o.Min = min; o.Max = max; o.Step = step;
                    o.Format = format;
                    o.Tooltip = tip;
                    o.Undoable = false;
                    o.EnabledWhen = () => _surface == null ? on : on = LocHandle.Selected != null && (enabled == null || enabled(LocHandle.Selected));
                    if (visible != null) o.VisibleWhen = () => _surface == null ? seen : seen = LocHandle.Selected != null && visible(LocHandle.Selected);
                }).Root;
            row.style.minHeight = ControlHeight;
            row.style.paddingLeft = row.style.paddingRight = Inset;
            row.Q<TextField>().style.fontSize = 13f;
            // Once it is laid out: the slider's parts exist by then.
            Facet.Events.On(row, (GeometryChangedEvent _) => { Bar(row); row.style.marginBottom = 2f * Gap; });
        }

        // An older PrismLib.UI that another mod loaded first has no SuiteRows: the row stays Facet's plain slider.
        private static void Bar(VisualElement row)
        {
            try { BarImpl(row); }
            catch (Exception) { }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void BarImpl(VisualElement row) => PrismLib.UI.Toolkit.SuiteRows.DressRow(row, Menu.TopazMenu.Bars());

        /// The open layer's elements afresh, after GameUiEditor has made their handles.
        internal static void Rebuild()
        {
            if (_list == null) return;
            _rows.Clear();
            _list.Clear();
            foreach (var h in GameUiEditor.Handles)
            {
                var row = new Row { Handle = h };
                var b = row.Button = Facet.Ui.Btn(_list, "", () => LocHandle.Selected = row.Handle);
                b.name = "positions-" + h.Label;
                Facet.Paint.Look(b, Entry);
                b.style.flexDirection = FlexDirection.Row;
                b.style.alignItems = Align.Center;
                Control(b, Inset - 1f);
                b.style.height = RowHeight;
                b.style.flexShrink = 0f;
                b.style.marginBottom = Gap;
                var name = row.Name = Facet.Ui.Text(b, h.Label);
                name.pickingMode = PickingMode.Ignore;
                name.style.flexGrow = 1f;
                name.style.flexShrink = 1f;
                name.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.Note = Facet.Ui.Muted(b, "Off");
                row.Note.pickingMode = PickingMode.Ignore;
                Facet.Events.On(b, (PointerEnterEvent _) => LocHandle.Hovered = row.Handle);
                Facet.Events.On(b, (PointerLeaveEvent _) => { if (LocHandle.Hovered == row.Handle) LocHandle.Hovered = null; });
                _rows.Add(row);
            }
            Sync();
        }

        // What is on screen and which is picked, as the handles say; something is always picked while anything shows.
        private static void Sync()
        {
            if (LocHandle.Selected == null || !LocHandle.Selected.Shown)
                LocHandle.Selected = _rows.Find(r => r.Handle != null && r.Handle.Shown)?.Handle;
            foreach (var r in _rows)
            {
                bool shown = r.Handle != null && r.Handle.Shown, selected = shown && LocHandle.Selected == r.Handle;
                if (r.Shown != shown)
                {
                    r.Shown = shown;
                    Facet.Paint.Enable(r.Button, shown);
                    Facet.Paint.Fg(r.Name, shown ? Facet.Role.Text : Facet.Role.TextMuted);
                    r.Note.style.display = shown ? DisplayStyle.None : DisplayStyle.Flex;
                    Facet.Words.Tip(r.Button, shown ? null : OffHelp);
                }
                if (r.Selected != selected)
                {
                    r.Selected = selected;
                    Facet.Paint.Select(r.Button, selected);
                    if (selected) ((ScrollView)_list).ScrollTo(r.Button);
                }
            }
            if (_offNote != null) _offNote.style.display = _rows.Exists(r => r.Shown == false) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Left of the middle until moved, and always with its title in reach.
        private static void Place()
        {
            if (_card == null || _surface == null || _surface.Root == null) return;
            Vector2 panel = _surface.Root.layout.size, size = _card.layout.size * _card.resolvedStyle.scale.value.x;
            if (!(panel.x > 0f && size.x > 0f)) return;   // NaN before the first layout
            if (_at == null) _at = new Vector2(panel.x * 0.24f, (panel.y - size.y) / 2f);
            var at = _at.Value;
            at.x = Mathf.Clamp(at.x, 0f, Mathf.Max(0f, panel.x - size.x));
            at.y = Mathf.Clamp(at.y, 0f, Mathf.Max(0f, panel.y - 50f));
            _at = at;
            _card.style.left = at.x;
            _card.style.top = at.y;
        }
    }
}
