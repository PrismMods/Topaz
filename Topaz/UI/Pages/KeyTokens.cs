using UnityEngine;

namespace Topaz.UI.Pages
{
    // Key-token helpers for the editor UI; the token table itself lives in KvTokens.
    internal static class KeyTokens
    {
        public static string TokenFromKeyCode(KeyCode kc) => KvTokens.TokenFromKeyCode(kc);

        public static string PrettyTokenLabel(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            // Special-token passthrough (KPS / Total are not real keys).
            if (token == "KPS" || token == "Total") return token;
            if (!KeyViewer.TryParseKey(token, out KeyCode kc)) return token;
            switch (kc)
            {
                case KeyCode.LeftShift:    return "LShift";
                case KeyCode.RightShift:   return "RShift";
                case KeyCode.LeftControl:  return "LCtrl";
                case KeyCode.RightControl: return "RCtrl";
                case KeyCode.LeftAlt:      return "LAlt";
                case KeyCode.RightAlt:     return "RAlt";
                case KeyCode.LeftCommand:  return "LCmd";
                case KeyCode.RightCommand: return "RCmd";
                case KeyCode.CapsLock:     return "Caps";
                case KeyCode.Return:       return "Enter";
                case KeyCode.Backspace:    return "Back";
                case KeyCode.Escape:       return "Esc";
                case KeyCode.UpArrow:      return "↑";
                case KeyCode.DownArrow:    return "↓";
                case KeyCode.LeftArrow:    return "←";
                case KeyCode.RightArrow:   return "→";
                default:                   return token;
            }
        }
    }
}
