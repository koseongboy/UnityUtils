using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    public enum StyleDomain
    {
        SceneObject,
        Asset,
    }

    // Stored in ProjectSettings so the styling is shared with everyone using the project.
    [FilePath("ProjectSettings/UnityUtilsStyleData.asset", FilePathAttribute.Location.ProjectFolder)]
    public class StyleData : ScriptableSingleton<StyleData>
    {
        [SerializeField] private List<StyleEntry> sceneObjects = new List<StyleEntry>();
        [SerializeField] private List<StyleEntry> assets = new List<StyleEntry>();

        private Dictionary<string, StyleEntry> sceneLookup;
        private Dictionary<string, StyleEntry> assetLookup;

        public bool TryGet(StyleDomain domain, string key, out StyleEntry entry)
        {
            entry = null;
            return !string.IsNullOrEmpty(key) && Lookup(domain).TryGetValue(key, out entry);
        }

        // iconId == null keeps the current icon; clearIcon removes it. Same for color.
        public void Apply(StyleDomain domain, string key, string iconId, bool clearIcon, Color? color, bool clearColor)
        {
            if (string.IsNullOrEmpty(key)) return;

            var lookup = Lookup(domain);
            var list = List(domain);
            if (!lookup.TryGetValue(key, out var entry))
            {
                entry = new StyleEntry { key = key };
                list.Add(entry);
                lookup[key] = entry;
            }

            if (clearIcon) entry.iconId = null;
            else if (iconId != null) entry.iconId = iconId;

            if (clearColor) entry.hasColor = false;
            else if (color.HasValue)
            {
                entry.hasColor = true;
                entry.color = color.Value;
            }

            if (entry.IsEmpty)
            {
                list.Remove(entry);
                lookup.Remove(key);
            }
        }

        public static event System.Action Changed;

        public void Persist()
        {
            Save(true);
            Changed?.Invoke();
        }

        private List<StyleEntry> List(StyleDomain domain) =>
            domain == StyleDomain.SceneObject ? sceneObjects : assets;

        private Dictionary<string, StyleEntry> Lookup(StyleDomain domain)
        {
            if (domain == StyleDomain.SceneObject)
                return sceneLookup ??= Build(sceneObjects);
            return assetLookup ??= Build(assets);
        }

        private static Dictionary<string, StyleEntry> Build(List<StyleEntry> list)
        {
            var dict = new Dictionary<string, StyleEntry>(list.Count);
            foreach (var e in list)
                if (!string.IsNullOrEmpty(e.key)) dict[e.key] = e;
            return dict;
        }
    }
}
