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

    // Waits for one key press for a rebind: the keyboard and mouse buttons, read like the
    // panel's key listener (legacy polling plus the game's async press list). Escape cancels.
    internal static class KeyCaptureService
    {
        private static Action<KeyCode> _onKey;
        private static Action _onCancel;
        private static int _armedFrame;
        private static KeyCode _found;
        private static readonly Action PollAction = Poll;
        private static readonly HashSet<KeyCode> AsyncDown = new HashSet<KeyCode>();

        internal static bool Active => _onKey != null;

        internal static void Start(Action<KeyCode> onKey, Action onCancel)
        {
            _onKey = onKey;
            _onCancel = onCancel;
            // The click that starts a capture must not bind itself.
            _armedFrame = Time.frameCount;
        }

        internal static void Cancel() { _onKey = null; _onCancel = null; }

        // Called once per frame by the mod's ticker.
        internal static void Tick()
        {
            if (_onKey == null || Time.frameCount <= _armedFrame) return;
            _found = KeyCode.None;
            TopazKv.Prism.PrismBridge.Exempt(PollAction);
            if (_found == KeyCode.None) return;
            Action<KeyCode> onKey = _onKey;
            Action onCancel = _onCancel;
            Cancel();
            if (_found == KeyCode.Escape) onCancel?.Invoke();
            else onKey(_found);
        }

        private static void Poll()
        {
#if DEBUG
            foreach (KeyCode k in HookInput.FakeHeld) { _found = k; return; }
#endif
            for (KeyCode k = KeyCode.Mouse0; k <= KeyCode.Mouse6; k++)
                if (Input.GetKeyDown(k)) { _found = k; return; }
            AsyncDown.Clear();
            Topaz.KeyLimiter.CollectStateKeys(Topaz.KeyLimiter.StateWentDown, AsyncDown);
            KeyCode[] keys = Keyboard;
            for (int i = 0; i < keys.Length; i++)
                if (Input.GetKeyDown(keys[i]) || AsyncDown.Contains(keys[i])) { _found = keys[i]; return; }
        }

        // Every keyboard KeyCode. By name, not value: F16-F24 sit past the mouse and joystick range.
        internal static readonly KeyCode[] Keyboard = BuildKeyboard();

        private static KeyCode[] BuildKeyboard()
        {
            var list = new List<KeyCode>();
            var seen = new HashSet<KeyCode>();   // Meta/Command/Apple share values
            foreach (string name in Enum.GetNames(typeof(KeyCode)))
            {
                if (name.StartsWith("Mouse") || name.StartsWith("Joystick") || name.StartsWith("Wheel")) continue;
                var k = (KeyCode)Enum.Parse(typeof(KeyCode), name);
                if (k != KeyCode.None && seen.Add(k)) list.Add(k);
            }
            return list.ToArray();
        }
    }
}
