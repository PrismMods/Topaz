using System;
using System.Collections.Generic;
using TopazKv.Overlay;
using UnityEngine;

namespace TopazKv.Features.Overlay
{
    internal static class OverlaySwitch
    {
        // As the row overlay's AnyViewerOn reads Topaz's settings.
        internal static bool Enabled
        {
            get
            {
                var s = Topaz.MainClass.Settings;
                return s != null && Topaz.MainClass.FeaturesOn && s.ShowKeyViewer && !s.ActiveHideAllUI && !Topaz.Settings.EditorSuppressed;
            }
        }
    }
}

namespace TopazKv.Overlay
{
    internal static class OverlayPreview
    {
        internal static bool Is(string id) => false;
        internal static void Register(string id, Func<Canvas> canvas, Func<IEnumerable<RectTransform>> frame, Action begin = null, Action end = null,
            Func<GameObject> shown = null) { }
        internal static void Unregister(string id) { }
    }
}

namespace TopazKv.UI.Utility
{
    // Quartz's drag handles. Topaz's Positions editor drags the roots instead, so these only hold what the overlay sets.
    internal sealed class ReorganizeHandle : MonoBehaviour
    {
        public RectTransform Target;
        public RectTransform Bounds;
        public Func<string> GetName;
        public Action OnMoved;

        internal static GameObject CreateDragSurface(RectTransform target, Func<string> getName, Action onMoved, bool ignoreLayout = false)
        {
            var drag = new GameObject("Drag", typeof(RectTransform));
            drag.transform.SetParent(target, false);
            drag.AddComponent<ReorganizeHandle>().GetName = getName;
            drag.SetActive(false);
            return drag;
        }

        internal static void SetLayoutTarget(GameObject drag, string id, Func<bool> movable = null, object owner = null) { }
        internal static void SetAnchorSource(GameObject drag, Func<bool> closest, Action<OverlayAnchor> setAnchor, Action<bool> setClosest) { }
        internal static void SetSizeSource(GameObject drag, Func<float> get, Action<float> set, float min, float max, string format = "0.00 x") { }
        internal static void SetRotationSource(GameObject drag, Func<float> get, Action<float> set) { }
    }

    internal static class Reorganizer
    {
        internal static void SnapAllAnchors() { }
    }
}
