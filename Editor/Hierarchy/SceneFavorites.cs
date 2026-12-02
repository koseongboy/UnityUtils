using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace KoSeongBoy.UnityUtils
{
    // Favorite scene GUIDs, kept per project in EditorPrefs.
    public static class SceneFavorites
    {
        private static HashSet<string> cache;

        private static string Key => "KoSeongBoy.UnityUtils.SceneFavorites." + PlayerSettings.productGUID;

        private static HashSet<string> Set =>
            cache ??= new HashSet<string>(EditorPrefs.GetString(Key, "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries));

        public static bool Contains(string guid) => Set.Contains(guid);

        public static void Toggle(string guid)
        {
            if (!Set.Remove(guid)) Set.Add(guid);
            EditorPrefs.SetString(Key, string.Join("\n", Set.ToArray()));
        }
    }
}
