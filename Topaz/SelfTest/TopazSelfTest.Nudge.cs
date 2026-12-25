#if DEBUG
using System.Collections;
using Topaz.UI;
using UnityEngine;

namespace Topaz
{
    internal static partial class TopazSelfTest
    {
        // The layout editor's arrow-key step: one screen pixel a press, and one undo step a press or hold.
        private static IEnumerator LayoutNudge()
        {
            GameUiEditor.Open();
            yield return null;
            yield return null;
            LocHandle h = null;
            foreach (var x in GameUiEditor.Handles)
                if (x != null && x.Shown && x.DragBy != null && !x.LockX) { h = x; break; }
            Check("layout-nudge.handle", h != null);
            if (h != null)
            {
                // The game's input is shut out as it is while the menu is open.
                LocHandle.Selected = h;
                yield return null;
                Check("layout-nudge.gate", PrismLib.UI.Toolkit.InputGate.Blocking == (UICore.Settings.BlockInputsWhileMenuOpen && !RDC.auto));
                Vector2 before = h.ScreenCenter();
                h.Nudge(new Vector2(1f, -1f));
                yield return null;
                yield return null;
                Vector2 moved = h.ScreenCenter() - before;
                Check("layout-nudge.one-pixel", Mathf.Abs(moved.x - 1f) < 0.1f && Mathf.Abs(moved.y + 1f) < 0.1f,
                    h.Label + " moved " + moved.ToString("0.00"));
                Facet.History.Undo();
                yield return null;
                yield return null;
                Vector2 back = h.ScreenCenter() - before;
                Check("layout-nudge.undo", back.magnitude < 0.1f, h.Label + " off by " + back.ToString("0.00"));

                // A held key: the press, then repeats. All of it is one undo step.
                h.Nudge(Vector2.right);
                for (int i = 0; i < 3; i++) h.HoldStep(Vector2.right);
                LocHandle.EndHold();
                yield return null;
                yield return null;
                moved = h.ScreenCenter() - before;
                Check("layout-nudge.hold", Mathf.Abs(moved.x - 4f) < 0.2f && Mathf.Abs(moved.y) < 0.1f,
                    h.Label + " moved " + moved.ToString("0.00"));
                Facet.History.Undo();
                yield return null;
                yield return null;
                back = h.ScreenCenter() - before;
                Check("layout-nudge.hold-undo", back.magnitude < 0.1f, h.Label + " off by " + back.ToString("0.00"));
            }
            GameUiEditor.Close();
            yield return null;
        }
    }
}
#endif
