using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Topaz.UI
{
    // The uGUI pieces the popups and the on-screen editors are built from.
    internal static class UIBuilder
    {
        public const float LabelFontSize = 15;
        public const float SmallCapsFontSize = 12;

        // uGUI TextAnchor → TMP alignment. TMP's Left/Center/Right are the
        // vertically-centered ("Middle*") variants.
        public static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft:    return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter:  return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight:   return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft:   return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight:  return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft:    return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter:  return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight:   return TextAlignmentOptions.BottomRight;
                default:                      return TextAlignmentOptions.Left;
            }
        }

        // Add a configured TMP label to an existing GameObject. Matches the legacy
        // Text defaults the builders assumed: no wrap, overflow, rich text on,
        // non-interactive.
        public static TextMeshProUGUI Tmp(GameObject go, string text, float size,
            TextAnchor anchor, Color color, bool wrap = false)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.font = Theme.TmpFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = Align(anchor);
            t.enableWordWrapping = wrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static GameObject Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        public static Image SolidImage(GameObject go, Color color)
        {
            var img = go.AddComponent<Image>();
            img.sprite = Theme.White;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, int size = (int)LabelFontSize, TextAnchor anchor = TextAnchor.MiddleLeft, Color? color = null)
        {
            var go = Rect("Label", parent);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return Tmp(go, text, size, anchor, color ?? Theme.Text);
        }
    }
}
