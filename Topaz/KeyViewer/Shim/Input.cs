using System;
using System.Collections.Generic;
using UnityEngine;

namespace TopazKv.Game
{
    internal static class HookInput
    {
#if DEBUG
        // Keys the self-test holds down.
        internal static readonly HashSet<KeyCode> FakeHeld = new HashSet<KeyCode>();
#endif

        internal static bool IsMacOSRuntime => Application.platform == RuntimePlatform.OSXPlayer;

        // Mouse keys are "not handled", so the overlay reads Input.GetKey(MouseN) as Topaz always has;
        // keyboard keys on macOS come from the window server through Topaz's bridge.
        internal static bool TryMacPhysicalKeyHeld(KeyCode key, out bool held) => TryMacKeyState(key, out held);

        internal static bool TryMacKeyState(KeyCode key, out bool held)
        {
#if DEBUG
            if (FakeHeld.Contains(key)) { held = true; return true; }
#endif
            held = false;
            if (!IsMacOSRuntime || (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6)) return false;
            held = Topaz.PrismBridge.KeyHeld(key);
            return true;
        }
    }

    // Quartz's native hook; the overlay polls instead, so nothing is tracked.
    internal static class HookKeys
    {
        internal static bool Held(KeyCode key) => false;
        internal static bool Tracked(KeyCode key) => false;
    }

    internal static class KeyBindSync
    {
        internal static void Register(string id, bool defaultOn, Func<bool> get, Action<bool> set) { }
        internal static void Raise() { }
    }
}
