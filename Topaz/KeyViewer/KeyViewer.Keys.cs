using UnityEngine;

namespace Topaz
{
    internal partial class KeyViewer
    {
        internal static bool TryParseKey(string token, out KeyCode result) => KvTokens.TryParse(token, out result);

        private static string GetDisplayName(KeyCode key) => KvTokens.DisplayName(key);
    }
}
