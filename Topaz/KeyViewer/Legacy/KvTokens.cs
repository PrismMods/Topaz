using System;
using System.Collections.Generic;
using UnityEngine;

namespace Topaz
{
    /* Key tokens of the row key viewer ("Tab", "LShift", "[", "LMB") and DM Note's globalKey
       names ("LEFT SHIFT", "NUMPAD 5", "MOUSE1"), both ways. KeyCode and the BCL only, so the
       offline tests can link it. */
    internal static class KvTokens
    {
        internal static bool TryParse(string token, out KeyCode result)
        {
            switch (token)
            {
                case "Tab":       result = KeyCode.Tab; return true;
                case "Caps":      result = KeyCode.CapsLock; return true;
                case "Space":     result = KeyCode.Space; return true;
                case "Enter":     result = KeyCode.Return; return true;
                case "Backspace": result = KeyCode.Backspace; return true;
                case "Escape":    result = KeyCode.Escape; return true;
                case "LShift":    result = KeyCode.LeftShift; return true;
                case "RShift":    result = KeyCode.RightShift; return true;
                case "LCtrl":     result = KeyCode.LeftControl; return true;
                case "RCtrl":     result = KeyCode.RightControl; return true;
                case "LAlt":      result = KeyCode.LeftAlt; return true;
                case "RAlt":      result = KeyCode.RightAlt; return true;
                case "LCmd":      result = KeyCode.LeftCommand; return true;
                case "RCmd":      result = KeyCode.RightCommand; return true;
                case "Up":        result = KeyCode.UpArrow; return true;
                case "Down":      result = KeyCode.DownArrow; return true;
                case "Left":      result = KeyCode.LeftArrow; return true;
                case "Right":     result = KeyCode.RightArrow; return true;
                case "[":         result = KeyCode.LeftBracket; return true;
                case "]":         result = KeyCode.RightBracket; return true;
                case "\\":        result = KeyCode.Backslash; return true;
                case ";":         result = KeyCode.Semicolon; return true;
                case "'":         result = KeyCode.Quote; return true;
                case ",":         result = KeyCode.Comma; return true;
                case ".":         result = KeyCode.Period; return true;
                case "/":         result = KeyCode.Slash; return true;
                case "`":         result = KeyCode.BackQuote; return true;
                case "-":         result = KeyCode.Minus; return true;
                case "=":         result = KeyCode.Equals; return true;
                case "LMB":       result = KeyCode.Mouse0; return true;
                case "RMB":       result = KeyCode.Mouse1; return true;
                default:
                    if (token.Length == 1)
                    {
                        char c = char.ToUpperInvariant(token[0]);
                        if (c >= 'A' && c <= 'Z') { result = (KeyCode)((int)KeyCode.A + (c - 'A')); return true; }
                        if (c >= '0' && c <= '9') { result = (KeyCode)((int)KeyCode.Alpha0 + (c - '0')); return true; }
                    }
                    try { result = (KeyCode)Enum.Parse(typeof(KeyCode), token, true); return true; }
                    catch { result = KeyCode.None; return false; }
            }
        }

        internal static string DisplayName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftBracket:  return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash:    return "\\";
                case KeyCode.Semicolon:    return ";";
                case KeyCode.Quote:        return "'";
                case KeyCode.Comma:        return ",";
                case KeyCode.Period:       return ".";
                case KeyCode.Slash:        return "/";
                case KeyCode.BackQuote:    return "`";
                case KeyCode.Minus:        return "-";
                case KeyCode.Equals:       return "=";
                case KeyCode.Tab:          return "⇥";
                case KeyCode.Space:        return "⎵";
                case KeyCode.Return:       return "⏎";
                case KeyCode.Backspace:    return "Back";
                case KeyCode.Escape:       return "Esc";
                case KeyCode.LeftShift:    return "L⇧";
                case KeyCode.RightShift:   return "R⇧";
                case KeyCode.LeftControl:  return "LCtrl";
                case KeyCode.RightControl: return "RCtrl";
                case KeyCode.LeftAlt:      return "LAlt";
                case KeyCode.RightAlt:     return "RAlt";
                case KeyCode.UpArrow:      return "↑";
                case KeyCode.DownArrow:    return "↓";
                case KeyCode.LeftArrow:    return "←";
                case KeyCode.RightArrow:   return "→";
                case KeyCode.Mouse0:       return "LMB";
                case KeyCode.Mouse1:       return "RMB";
                default:
                    string s = key.ToString();
                    if (s.StartsWith("Alpha")) return s.Substring(5);
                    return s;
            }
        }

        // DM Note's globalKey table (src/renderer/utils/input/KeyMaps.ts). Letters, digits,
        // F-keys and numpad digits are derived.
        private static readonly Dictionary<KeyCode, string> _toDm = new Dictionary<KeyCode, string>
        {
            { KeyCode.LeftShift, "LEFT SHIFT" }, { KeyCode.RightShift, "RIGHT SHIFT" },
            { KeyCode.LeftControl, "LEFT CTRL" }, { KeyCode.RightControl, "25" },
            { KeyCode.LeftAlt, "LEFT ALT" }, { KeyCode.RightAlt, "21" },
            { KeyCode.LeftCommand, "91" }, { KeyCode.RightCommand, "92" },
            { KeyCode.Space, "SPACE" }, { KeyCode.Return, "RETURN" }, { KeyCode.Tab, "TAB" },
            { KeyCode.Backspace, "BACKSPACE" }, { KeyCode.CapsLock, "CAPS LOCK" }, { KeyCode.Escape, "ESCAPE" },
            { KeyCode.UpArrow, "UP ARROW" }, { KeyCode.DownArrow, "DOWN ARROW" },
            { KeyCode.LeftArrow, "LEFT ARROW" }, { KeyCode.RightArrow, "RIGHT ARROW" },
            { KeyCode.Minus, "MINUS" }, { KeyCode.Equals, "EQUALS" },
            { KeyCode.LeftBracket, "SQUARE BRACKET OPEN" }, { KeyCode.RightBracket, "SQUARE BRACKET CLOSE" },
            { KeyCode.Semicolon, "SEMICOLON" }, { KeyCode.Quote, "QUOTE" }, { KeyCode.BackQuote, "SECTION" },
            { KeyCode.Backslash, "BACKSLASH" }, { KeyCode.Comma, "COMMA" }, { KeyCode.Period, "DOT" },
            { KeyCode.Slash, "FORWARD SLASH" },
            { KeyCode.KeypadMultiply, "NUMPAD MULTIPLY" }, { KeyCode.KeypadPlus, "NUMPAD PLUS" },
            { KeyCode.KeypadMinus, "NUMPAD MINUS" }, { KeyCode.KeypadPeriod, "NUMPAD DELETE" },
            { KeyCode.KeypadDivide, "NUMPAD DIVIDE" }, { KeyCode.KeypadEnter, "NUMPAD RETURN" },
            { KeyCode.Print, "PRINT SCREEN" }, { KeyCode.ScrollLock, "SCROLL LOCK" }, { KeyCode.Pause, "19" },
            { KeyCode.Insert, "INS" }, { KeyCode.Home, "HOME" }, { KeyCode.PageUp, "PAGE UP" },
            { KeyCode.Delete, "DELETE" }, { KeyCode.End, "END" }, { KeyCode.PageDown, "PAGE DOWN" },
            { KeyCode.Menu, "CONTEXT MENU" },
            { KeyCode.Mouse0, "MOUSE1" }, { KeyCode.Mouse1, "MOUSE2" }, { KeyCode.Mouse2, "MOUSE3" },
            { KeyCode.Mouse3, "MOUSE4" }, { KeyCode.Mouse4, "MOUSE5" },
        };

        // Names other exporters (KRP, older DM Note builds) use for the same keys, normalized
        // like FromDm does (no spaces, upper).
        private static readonly Dictionary<string, KeyCode> _aliases = new Dictionary<string, KeyCode>
        {
            { "ENTER", KeyCode.Return }, { "ESC", KeyCode.Escape }, { "PERIOD", KeyCode.Period },
            { "SLASH", KeyCode.Slash }, { "INSERT", KeyCode.Insert }, { "CAPSLOCK", KeyCode.CapsLock },
            { "EQUAL", KeyCode.Equals }, { "PLUS", KeyCode.Plus },
            { "BACKQUOTE", KeyCode.BackQuote }, { "BACKTICK", KeyCode.BackQuote },
            { "LSHIFT", KeyCode.LeftShift }, { "RSHIFT", KeyCode.RightShift },
            { "LCTRL", KeyCode.LeftControl }, { "LCONTROL", KeyCode.LeftControl }, { "LEFTCONTROL", KeyCode.LeftControl },
            { "CTRL", KeyCode.LeftControl }, { "CONTROL", KeyCode.LeftControl },
            { "RCTRL", KeyCode.RightControl }, { "RCONTROL", KeyCode.RightControl }, { "RIGHTCONTROL", KeyCode.RightControl },
            { "RIGHTCTRL", KeyCode.RightControl }, { "HANJA", KeyCode.RightControl },
            { "LALT", KeyCode.LeftAlt }, { "RALT", KeyCode.RightAlt }, { "RIGHTALT", KeyCode.RightAlt },
            { "ALTGR", KeyCode.RightAlt }, { "HANGUL", KeyCode.RightAlt },
            { "LEFTBRACKET", KeyCode.LeftBracket }, { "LBRACKET", KeyCode.LeftBracket }, { "OPENBRACKET", KeyCode.LeftBracket },
            { "RIGHTBRACKET", KeyCode.RightBracket }, { "RBRACKET", KeyCode.RightBracket }, { "CLOSEBRACKET", KeyCode.RightBracket },
            { "UP", KeyCode.UpArrow }, { "DOWN", KeyCode.DownArrow }, { "LEFT", KeyCode.LeftArrow }, { "RIGHT", KeyCode.RightArrow },
            { "NUMPADENTER", KeyCode.KeypadEnter }, { "NUMPADADD", KeyCode.KeypadPlus }, { "NUMPADSUBTRACT", KeyCode.KeypadMinus },
            { "NUMPADDECIMAL", KeyCode.KeypadPeriod }, { "NUMPADPERIOD", KeyCode.KeypadPeriod }, { "NUMPADDOT", KeyCode.KeypadPeriod },
            { "NUMPADSTAR", KeyCode.KeypadMultiply }, { "NUMPADEQUALS", KeyCode.KeypadEquals },
            { "CONTEXTMENU", KeyCode.Menu }, { "APPS", KeyCode.Menu },
        };

        // Windows virtual-key codes DM Note stores as bare numbers (keys its label table lacks).
        private static readonly Dictionary<int, KeyCode> _vk = new Dictionary<int, KeyCode>
        {
            { 19, KeyCode.Pause }, { 21, KeyCode.RightAlt }, { 25, KeyCode.RightControl },
            { 91, KeyCode.LeftCommand }, { 92, KeyCode.RightCommand }, { 93, KeyCode.Menu },
        };

        private static Dictionary<string, KeyCode> _fromDm;

        internal static string ToDm(KeyCode kc)
        {
            if (_toDm.TryGetValue(kc, out string s)) return s;
            if (kc >= KeyCode.A && kc <= KeyCode.Z) return ((char)('A' + (kc - KeyCode.A))).ToString();
            if (kc >= KeyCode.Alpha0 && kc <= KeyCode.Alpha9) return ((char)('0' + (kc - KeyCode.Alpha0))).ToString();
            if (kc >= KeyCode.Keypad0 && kc <= KeyCode.Keypad9) return "NUMPAD " + (kc - KeyCode.Keypad0);
            return kc.ToString().ToUpperInvariant();   // F1…F15 etc. — DM Note's own fallback naming
        }

        internal static KeyCode FromDm(string name)
        {
            if (string.IsNullOrEmpty(name)) return KeyCode.None;
            string n = name.Replace(" ", "").Replace("_", "").Replace("-", "").ToUpperInvariant();
            if (n.Length == 0) return KeyCode.None;
            if (n.Length > 1 && int.TryParse(n, out int vk))
                return _vk.TryGetValue(vk, out KeyCode mapped) ? mapped
                     : Enum.IsDefined(typeof(KeyCode), vk) ? (KeyCode)vk : KeyCode.None;
            // KeyboardEvent.code style ("KeyA", "Digit1") from older exports.
            if (n.Length == 4 && n.StartsWith("KEY")) n = n.Substring(3);
            if (n.Length == 6 && n.StartsWith("DIGIT")) n = n.Substring(5);
            if (_fromDm == null)
            {
                _fromDm = new Dictionary<string, KeyCode>();
                foreach (var kv in _toDm) _fromDm[kv.Value.Replace(" ", "")] = kv.Key;
                for (int i = 0; i < 10; i++) _fromDm["NUMPAD" + i] = KeyCode.Keypad0 + i;
            }
            if (_fromDm.TryGetValue(n, out KeyCode kc) || _aliases.TryGetValue(n, out kc)) return kc;
            if (n.Length == 1)
            {
                char c = n[0];
                if (c >= 'A' && c <= 'Z') return KeyCode.A + (c - 'A');
                if (c >= '0' && c <= '9') return KeyCode.Alpha0 + (c - '0');
            }
            // Unity's own names ("LeftShift"). Digit-led strings would parse as raw enum values.
            if (!char.IsDigit(n[0]) && Enum.TryParse(n, true, out kc)) return kc;
            return KeyCode.None;
        }

        internal static string TokenFromKeyCode(KeyCode kc)
        {
            switch (kc)
            {
                case KeyCode.Tab:          return "Tab";
                case KeyCode.CapsLock:     return "Caps";
                case KeyCode.Space:        return "Space";
                case KeyCode.Return:       return "Enter";
                case KeyCode.Backspace:    return "Backspace";
                case KeyCode.Escape:       return "Escape";
                case KeyCode.LeftShift:    return "LShift";
                case KeyCode.RightShift:   return "RShift";
                case KeyCode.LeftControl:  return "LCtrl";
                case KeyCode.RightControl: return "RCtrl";
                case KeyCode.LeftAlt:      return "LAlt";
                case KeyCode.RightAlt:     return "RAlt";
                case KeyCode.LeftCommand:  return "LCmd";
                case KeyCode.RightCommand: return "RCmd";
                case KeyCode.UpArrow:      return "Up";
                case KeyCode.DownArrow:    return "Down";
                case KeyCode.LeftArrow:    return "Left";
                case KeyCode.RightArrow:   return "Right";
                case KeyCode.LeftBracket:  return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash:    return "\\";
                case KeyCode.Semicolon:    return ";";
                case KeyCode.Quote:        return "'";
                case KeyCode.Comma:        return ",";
                case KeyCode.Period:       return ".";
                case KeyCode.Slash:        return "/";
                case KeyCode.BackQuote:    return "`";
                case KeyCode.Minus:        return "-";
                case KeyCode.Equals:       return "=";
                case KeyCode.Mouse0:       return "LMB";
                case KeyCode.Mouse1:       return "RMB";
            }
            if (kc >= KeyCode.Alpha0 && kc <= KeyCode.Alpha9)
                return ((int)(kc - KeyCode.Alpha0)).ToString();
            return kc.ToString();
        }
    }
}
