using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Topaz.UI
{
    /* The card beside GameUiEditor's handles: the layers, every element of the open layer (so one that
       overlaps another, or sits off the screen, can still be picked) and the picked one's exact place.
       Apart from the editor, which MainClass also closes where no Facet is loaded. */
    internal static class EditorPanel
    {
        private const float Width = 288f, ListHeight = 340f;

        private static Facet.Surface _surface;
        private static VisualElement _card, _list;
        // The card's corner in panel points, kept for the session once the player has moved it.
        private static Vector2? _at;
        private static readonly List<Row> _rows = new List<Row>();

        private sealed class Row
        {
            public LocHandle Handle;
            public Button Button;
            public Label Note;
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
        };

        internal static void Open()
        {
            var host = Menu.TopazMenu.Shell.Adapter.Host;   // the menu's host, so the card wears its theme and fonts
            _surface = new Facet.Surface(host, "topaz.positions", Facet.Layer.Window);
            if (_surface.Root == null) return;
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
            Facet.Ui.SetRadius(_card, 5f);
            Facet.Ui.SetPadding(_card, 10f);
            Facet.Events.On(_card, (GeometryChangedEvent _) => Place());
            Facet.Events.On(_surface.Root, (GeometryChangedEvent _) => Place());

            Header();
            Layers();
            _list = Facet.Ui.Scroll(_card);
            _list.style.flexGrow = 0f;
            _list.style.maxHeight = ListHeight;
            Fields();
            Rebuild();
            Facet.Ui.Every(_card, 50, Sync);
        }

        internal static void Close()
        {
            var s = _surface;
            _surface = null;
            _card = _list = null;
            _rows.Clear();
            s?.Dispose();
        }

        /// Ends typing in a field, which writes its value to the element still picked.
        internal static void Commit()
            => (_surface?.Root?.panel?.focusController?.focusedElement as VisualElement)?.Blur();

        // ── Parts ──────────────────────────────────────────────────────────

        private static void Header()
        {
            var head = Facet.Ui.Row(_card);
            head.style.marginBottom = 8f;
            var title = Facet.Ui.Text(head, "Edit Positions", 15f);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.flexGrow = 1f;
            title.style.height = 30f;
            title.style.paddingLeft = 8f;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            Facet.Words.Tip(title, "Drag to move (Shift: 1 axis)  ·  Grips / scroll to scale  ·  Knob to rotate (Shift: 15°)  ·  Right-click reset  ·  Ctrl/⌘+Z undo");

            // The title is the card's grip. Places are read on the root: the title moves with the card.
            bool held = false;
            Vector2 grabbed = Vector2.zero, from = Vector2.zero;
            Facet.Ui.Pointer(title,
                (p, b) => { held = b == 0; grabbed = title.ChangeCoordinatesTo(_surface.Root, p); from = _at ?? Vector2.zero; },
                p => { if (held) { _at = from + title.ChangeCoordinatesTo(_surface.Root, p) - grabbed; Place(); } },
                (p, b) => held = false);

            var tools = Facet.Controls.Toolbar(head);
            tools.UndoRedo();
            foreach (var b in tools.Root.Query<Button>().ToList()) b.style.fontSize = 22f;
            var items = tools.Root[0];
            items.style.paddingLeft = 0f;
            items.style.paddingRight = 4f;

            var done = Facet.Ui.Btn(head, "Done", GameUiEditor.Close);
            done.name = "positions-done";
            Facet.Paint.Look(done, Facet.Theme.For(done).Looks.AccentButton);
            done.style.height = 28f;
            done.style.marginRight = 0f;
            done.style.paddingLeft = done.style.paddingRight = 12f;
        }

        private static void Layers()
        {
            var bar = Facet.Controls.Chips(_card, Facet.Bind.To(() => GameUiEditor.CurrentLayer, GameUiEditor.SwitchLayer),
                new[] { GameUiEditor.Layer.GameUi, GameUiEditor.Layer.Overlay, GameUiEditor.Layer.Results },
                l => l == GameUiEditor.Layer.GameUi ? "Game UI" : l.ToString()).Root;
            bar.name = "positions-layers";
            bar.style.marginBottom = 8f;
            foreach (var b in bar.Query<Button>().ToList())
            {
                Facet.Paint.Look(b, Quiet);
                b.style.height = 28f;
                b.style.paddingLeft = b.style.paddingRight = 9f;
            }
        }

        private static void Fields()
        {
            var line = Facet.Ui.Box(_card);
            line.style.height = 1f;
            line.style.marginTop = line.style.marginBottom = 8f;
            Facet.Paint.Bg(line, Facet.Role.Line);

            // The element's middle, as a share of the screen from its bottom left: 50 and 50 is dead centre.
            Number("Horizontal", "0.0'%'", h => h.Middle.x, (h, v) => h.MoveTo(new Vector2(v, h.Middle.y)), h => !h.LockX);
            Number("Vertical", "0.0'%'", h => h.Middle.y, (h, v) => h.MoveTo(new Vector2(h.Middle.x, v)));
            Number("Size", "0.00", h => h.GetScale(), (h, v) => h.SetScale(v), null, h => h.GetScale != null && h.SetScale != null);
            Number("Rotation", "0'°'", h => h.GetRotation(), (h, v) => h.SetRotation(v), null, h => h.GetRotation != null && h.SetRotation != null);

            var foot = Facet.Ui.Row(_card);
            foot.style.justifyContent = Justify.FlexEnd;
            foot.style.marginTop = 6f;
            foot.style.paddingRight = 4f;
            var reset = Facet.Ui.Btn(foot, "Reset", () => LocHandle.Selected?.ResetNow());
            reset.name = "positions-reset";
            reset.style.height = 28f;
            reset.style.marginRight = 0f;
            reset.style.paddingLeft = reset.style.paddingRight = 12f;
        }

        // A typed value of the picked element. EditorUndo records it, like a drag, so the row itself does not.
        private static void Number(string label, string format, Func<LocHandle, float> get, Action<LocHandle, float> set,
                                   Func<LocHandle, bool> enabled = null, Func<LocHandle, bool> visible = null)
        {
            Facet.Controls.Number(_card, label, Facet.Bind.To(
                () => { var h = LocHandle.Selected; return h != null && (visible == null || visible(h)) ? get(h) : 0f; },
                v => { var h = LocHandle.Selected; if (h != null) h.Edit(() => set(h, v)); }),
                o =>
                {
                    o.Id = "positions-" + label;
                    o.Format = format;
                    o.Undoable = false;
                    o.EnabledWhen = () => LocHandle.Selected != null && (enabled == null || enabled(LocHandle.Selected));
                    if (visible != null) o.VisibleWhen = () => LocHandle.Selected != null && visible(LocHandle.Selected);
                });
        }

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
                b.style.height = 28f;
                b.style.marginRight = 0f;
                b.style.marginBottom = 2f;
                b.style.paddingLeft = b.style.paddingRight = 10f;
                var name = Facet.Ui.Text(b, h.Label);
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
                    r.Note.style.display = shown ? DisplayStyle.None : DisplayStyle.Flex;
                }
                if (r.Selected != selected)
                {
                    r.Selected = selected;
                    Facet.Paint.Select(r.Button, selected);
                    if (selected) ((ScrollView)_list).ScrollTo(r.Button);
                }
            }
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
