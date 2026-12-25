using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Topaz.UI
{
    /* The suggested offset's card; Overlay.OffsetSuggestion decides when it shows and what it says. It looks and moves
       like the position editor's, but on the layer that is no window: Escape and every key go to the game, since any
       key starts the level again. Only a press of the mouse that is on the card is kept from it (TakesMouse). */
    internal static class OffsetCard
    {
        internal struct Choice
        {
            internal string Label, Change;   // Change: what it would do, at the row's other end; null for a plain button
            internal bool Main;
            internal Action Click;
        }

        private const float Width = 280f, Edge = 8f, Inset = 8f, ControlHeight = 28f, Gap = 2f;

        private static Facet.Surface _surface, _leaving;   // _leaving: closed, still fading out
        private static VisualElement _card, _body;
        private static bool _held;   // being dragged
        private static readonly List<(VisualElement Face, Action Click)> _buttons = new List<(VisualElement, Action)>();

        internal static bool Shown => _card != null;

        /// Opens it, or changes what it says where it stands. text is translated already, a label is not.
        internal static void Show(string text, params Choice[] choices)
        {
            if (_card == null && !Open()) return;
            _body.Clear();
            _buttons.Clear();
            var said = Facet.Ui.Text(_body, text, 13f, own: true);
            said.style.whiteSpace = WhiteSpace.Normal;
            said.style.paddingLeft = said.style.paddingRight = Inset;
            said.style.marginBottom = Edge - Gap;
            VisualElement foot = null;
            foreach (var c in choices)
            {
                if (c.Change != null) { Row(c); continue; }
                if (foot == null)
                {
                    foot = Facet.Ui.Row(_body);
                    foot.style.justifyContent = Justify.FlexEnd;
                    foot.style.marginTop = Edge - Gap;
                }
                var b = Button(foot, c.Label, c);
                EditorPanel.Control(b, 12f);
                b.style.marginLeft = 6f;
                if (c.Main) Facet.Paint.Look(b, Facet.Theme.For(b).Looks.AccentButton);
            }
        }

        // A whole line to click: the name at its start, the change at its end.
        private static void Row(Choice c)
        {
            var b = Button(_body, "", c);
            EditorPanel.Control(b, Inset - 1f);   // its border is the last unit
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.marginBottom = Gap;
            var name = Facet.Ui.Text(b, c.Label, 13f);
            name.style.flexGrow = 1f;
            name.style.flexShrink = 1f;
            name.style.unityTextAlign = TextAnchor.MiddleLeft;
            var change = Facet.Ui.Muted(b, c.Change, own: true);
            change.style.flexShrink = 0f;
            change.style.marginLeft = Edge;
            name.pickingMode = change.pickingMode = PickingMode.Ignore;
        }

        private static Button Button(VisualElement parent, string label, Choice c)
        {
            var s = _surface;
            Action click = () => { if (_surface == s) c.Click(); };   // not while it fades out
            var b = Facet.Ui.Btn(parent, label, click);
            b.focusable = false;   // Tab, the arrows and Space are playing keys
            _buttons.Add((b, click));
            return b;
        }

        private static bool Open()
        {
            Leave();
            var adapter = Menu.TopazMenu.Shell.Adapter;   // the menu's host, so the card wears its theme and fonts
            Menu.TopazMenu.Dress();
            _surface = new Facet.Surface(adapter.Host, "topaz.offset", Facet.Layer.Hud);
            if (_surface.Root == null) { _surface.Dispose(); _surface = null; return false; }

            _card = Facet.Ui.Card(_surface.Root);
            _card.name = "offset-card";
            Facet.Paint.Look(_card, new Facet.Look { Bg = Facet.Role.Panel, Border = Facet.Role.Line });
            _card.style.position = Position.Absolute;
            _card.style.width = Width;
            _card.style.transformOrigin = new TransformOrigin(0f, 0f);
            _card.style.scale = new Scale(new Vector3(adapter.Scale, adapter.Scale, 1f));
            Facet.Ui.SetRadius(_card, 6f);
            Facet.Ui.SetPadding(_card, Edge);
            Facet.Events.On(_card, (GeometryChangedEvent _) => Place());
            Facet.Events.On(_surface.Root, (GeometryChangedEvent _) => Place());

            var title = Facet.Ui.Text(_card, "Suggested offset", 14f);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.height = ControlHeight;
            title.style.paddingLeft = Inset;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            // The title is the card's grip. Places are read on the root: the title moves with the card.
            Vector2 grabbed = Vector2.zero;
            Facet.Ui.Pointer(title,
                (p, b) => { _held = b == 0; if (Shown) grabbed = title.ChangeCoordinatesTo(_surface.Root, p) - Corner; },
                p => { if (_held && Shown) MoveTo(title.ChangeCoordinatesTo(_surface.Root, p) - grabbed); },
                (p, b) => { if (_held) MainClass.Host.SaveSettings(MainClass.Settings); _held = false; });

            _body = Facet.Ui.Box(_card);
            EditorPanel.Move(_surface, _card, true, s => _surface == s, null);
            return true;
        }

        internal static void Close()
        {
            var s = _surface;
            var card = _card;
            _surface = null;
            _card = _body = null;
            _held = false;
            _buttons.Clear();
            if (s == null) return;
            s.Visible = false;
            _leaving = s;
            EditorPanel.Move(s, card, false, x => _leaving == x, Leave);
        }

        private static void Leave()
        {
            var s = _leaving;
            _leaving = null;
            s?.Dispose();
        }

        /// For InputGate.Block: a press on the card is not the game's, where a click starts the level again.
        internal static bool TakesMouse()
        {
            if (_card == null) return false;
            bool used = false;
            for (int i = 0; i < 3 && !used; i++) used = Input.GetMouseButton(i) || Input.GetMouseButtonUp(i);
            return used && (_held || Over(Input.mousePosition));
        }

        private static bool Over(Vector2 mouse)
        {
            var panel = _surface?.Root?.panel;
            return panel != null && _card.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(mouse.x, Screen.height - mouse.y)));
        }

        // ── Where it stands: its top left corner where the player left it, and all of it on the screen ──

        private static Vector2 Corner => new Vector2(_card.resolvedStyle.left, _card.resolvedStyle.top);

        private static void MoveTo(Vector2 corner)
        {
            Vector2 screen = _surface.Root.layout.size;
            if (!(screen.x > 0f)) return;
            MainClass.Settings.OffsetWindowX = corner.x / screen.x;
            MainClass.Settings.OffsetWindowY = 1f - corner.y / screen.y;   // kept from the bottom
            Place();
        }

        private static void Place()
        {
            if (_card == null || _surface?.Root == null) return;
            Vector2 screen = _surface.Root.layout.size, size = _card.layout.size * _card.resolvedStyle.scale.value.x;
            if (!(screen.x > 0f && size.x > 0f)) return;   // NaN before the first layout
            var s = MainClass.Settings;
            _card.style.left = Mathf.Clamp(s.OffsetWindowX * screen.x, 0f, Mathf.Max(0f, screen.x - size.x));
            _card.style.top = Mathf.Clamp((1f - s.OffsetWindowY) * screen.y, 0f, Mathf.Max(0f, screen.y - size.y));
        }

#if DEBUG
        internal static int Buttons => _buttons.Count;

        /// Clicks the nth button, if the pointer would really reach it there.
        internal static bool Press(int n)
        {
            if (_card == null || n >= _buttons.Count) return false;
            var (face, click) = _buttons[n];
            if (_surface.Root.panel.Pick(face.worldBound.center) != face) return false;
            click();
            return true;
        }

        internal static bool OnScreen()
        {
            if (_card == null) return false;
            Rect all = _surface.Root.worldBound, card = _card.worldBound;
            return card.width > 1f && card.xMin >= -1f && card.yMin >= -1f && card.xMax <= all.xMax + 1f && card.yMax <= all.yMax + 1f;
        }
#endif
    }
}
