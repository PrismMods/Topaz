using System;
using UnityEngine;
using Topaz.UI;

namespace Topaz
{
    /* The suggested offset, once the attempt has enough hits (HitOffsets.TrySuggest). Its card shows only after a
       death and goes when the level starts again; it comes back at every death until it is used or ignored
       (HeldOffset). It asks where the change should go: the game's offset, or this level only.
       Every step works the numbers out again, since the pause menu can change the offset. */
    public partial class Overlay
    {
        private readonly HeldOffset _held = new HeldOffset();
        private bool _offerOn;
        private float _offerInput;     // the input offset the card was last filled in for
        private bool _offerCursor;     // we turned the cursor on

        private static bool Died => scrController.instance != null && scrController.instance.state == States.Fail2;

        // Per frame, from UpdateTimingGraphVisibility: it shows where the graph does.
        private void UpdateOffsetOffer(bool on)
        {
            on = on && Died;
            if (on == _offerOn && (!on || LevelOffset.InputMs == _offerInput)) return;
            _offerOn = on;
            if (on) OfferOffset(); else CloseOffer();
        }

        private bool TryOffer(out float ms) => _held.TryGet(LevelOffset.TotalMs, LevelOffset.Device, out ms);

        internal void OfferOffset()
        {
            _offerInput = LevelOffset.InputMs;
            _held.Enter(LevelOffset.CurrentKey());
            if (Offsets.TrySuggest(out float ms)) _held.Suggest(ms, LevelOffset.TotalMs, LevelOffset.Device);
            if (!TryOffer(out ms)) { CloseOffer(); return; }
            OffsetCard.Show(string.Format(Loc.T(ms > 0f ? "Your hits are {0} ms late" : "Your hits are {0} ms early"), Mathf.Abs(Mathf.RoundToInt(ms))),
                new OffsetCard.Choice { Label = "Ignore", Click = IgnoreOffset },
                new OffsetCard.Choice { Label = "Fix offset", Click = ChooseOffsetTarget, Main = true });
            if (Cursor.visible) return;
            Cursor.visible = true;
            _offerCursor = true;
        }

        private void IgnoreOffset()
        {
            _held.Ignore();
            CloseOffer();
        }

        internal void ChooseOffsetTarget()
        {
            if (!TryOffer(out float ms)) { CloseOffer(); return; }
            float input = LevelOffset.InputMs;
            string title = Loc.T("Where should the offset change?");
            var all = new OffsetCard.Choice
            {
                Label = "All levels (game setting)", Change = Mathf.RoundToInt(input) + " → " + Mathf.RoundToInt(input + ms) + " ms",
                Click = () => ApplyOffset(false),
            };
            var cancel = new OffsetCard.Choice { Label = "Cancel", Click = OfferOffset };
            if (!LevelOffset.HasLevel) { OffsetCard.Show(title, all, cancel); return; }
            double level = LevelOffset.LevelMs;
            OffsetCard.Show(title, all, new OffsetCard.Choice
            {
                Label = "This level only", Change = Signed(level) + " → " + Signed(level + ms * LevelOffset.Pitch) + " ms",
                Click = () => ApplyOffset(true),
            }, cancel);
        }

        internal void ApplyOffset(bool levelOnly)
        {
            if (!TryOffer(out float ms)) { CloseOffer(); return; }
            try
            {
                if (levelOnly) LevelOffset.SetLevel(LevelOffset.LevelMs + ms * LevelOffset.Pitch);
                else LevelOffset.SetInput(Mathf.RoundToInt(LevelOffset.InputMs + ms));
                _held.Use();
                OffsetCard.Show(Loc.T(levelOnly ? "Saved for this level. It starts with your next try."
                                                : "Saved in the game's settings."));
            }
            catch (Exception e)
            {
                TopazLog.Log("[offset] apply failed: " + e);
                OffsetCard.Show(Loc.T("The offset could not be changed."));
            }
            _offerInput = LevelOffset.InputMs;   // our own change: keep the message up
        }

        private static string Signed(double ms)
        {
            int r = (int)Math.Round(ms);
            return (r > 0 ? "+" : "") + r;
        }

        private void CloseOffer()
        {
            OffsetCard.Close();
            if (!_offerCursor) return;
            _offerCursor = false;
            // Back to playing: hidden again, as the game had it. Leaving the level, the game decides.
            var c = scrController.instance;
            if (inLevel && c != null && !c.paused) Cursor.visible = false;
        }
    }
}
