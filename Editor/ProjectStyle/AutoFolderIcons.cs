using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace KoSeongBoy.UnityUtils
{
    // Picks a badge icon id for a folder from its name or dominant content type. Results are cached per GUID.
    public static class AutoFolderIcons
    {
        private const string PrefKey = "KoSeongBoy.UnityUtils.AutoFolderIcons";
        private const string MenuPath = "Tools/UnityUtils/Project/Auto Folder Icons";
        private const int MaxFiles = 300;

        private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        private static readonly (string[] names, string icon)[] NameRules =
        {
            (new[] { "scripts", "script", "code" }, "Script"),
            (new[] { "materials", "material" }, "Material"),
            (new[] { "prefabs", "prefab" }, "Prefab"),
            (new[] { "scenes", "scene" }, "Scene"),
            (new[] { "textures", "texture", "sprites", "images" }, "Texture"),
            (new[] { "audio", "sounds", "sound", "music", "sfx" }, "AudioClip"),
            (new[] { "shaders", "shader" }, "Shader"),
            (new[] { "fonts", "font" }, "Font"),
        };

        private static readonly Dictionary<string, string> ExtensionIcons = new Dictionary<string, string>
        {
            { ".cs", "Script" }, { ".asmdef", "Script" }, { ".asmref", "Script" },
            { ".mat", "Material" },
            { ".prefab", "Prefab" },
            { ".unity", "Scene" },
            { ".png", "Texture" }, { ".jpg", "Texture" }, { ".jpeg", "Texture" }, { ".tga", "Texture" },
            { ".psd", "Texture" }, { ".tif", "Texture" }, { ".tiff", "Texture" }, { ".exr", "Texture" },
            { ".wav", "AudioClip" }, { ".mp3", "AudioClip" }, { ".ogg", "AudioClip" }, { ".aif", "AudioClip" },
            { ".aiff", "AudioClip" },
            { ".shader", "Shader" }, { ".cginc", "Shader" }, { ".hlsl", "Shader" }, { ".shadergraph", "Shader" },
            { ".ttf", "Font" }, { ".otf", "Font" }, { ".fontsettings", "Font" },
        };

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        public static void Invalidate() => cache.Clear();

        public static string GetIconId(string guid, string path)
        {
            if (cache.TryGetValue(guid, out var cached)) return cached;
            var id = Compute(path);
            cache[guid] = id;
            return id;
        }

        private static string Compute(string path)
        {
            var name = Path.GetFileName(path).ToLowerInvariant();
            foreach (var (names, icon) in NameRules)
                if (Array.IndexOf(names, name) >= 0) return icon;

            string fullPath;
            try { fullPath = Path.GetFullPath(path); }
            catch (Exception) { return null; }
            if (!Directory.Exists(fullPath)) return null;

            var counts = new Dictionary<string, int>();
            int total = 0;
            try
            {
                foreach (var file in Directory.EnumerateFiles(fullPath, "*", SearchOption.AllDirectories))
                {
                    var ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".meta") continue;
                    if (++total > MaxFiles) break;
                    if (!ExtensionIcons.TryGetValue(ext, out var icon)) continue;
                    counts.TryGetValue(icon, out var n);
                    counts[icon] = n + 1;
                }
            }
            catch (Exception) { return null; }

            if (total == 0) return null;
            if (total > MaxFiles) total = MaxFiles;

            string best = null;
            int bestCount = 0;
            foreach (var kv in counts)
                if (kv.Value > bestCount) { best = kv.Key; bestCount = kv.Value; }

            return best != null && bestCount * 2 > total ? best : null;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            EditorApplication.RepaintProjectWindow();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }

    public class ProjectStylePostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            AutoFolderIcons.Invalidate();
        }
    }
}
