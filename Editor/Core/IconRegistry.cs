using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Maps a stable string id to one of Unity's built-in editor icons.
    public static class IconRegistry
    {
        private static readonly List<string> ids = new List<string>();
        private static readonly Dictionary<string, Func<Texture>> sources = new Dictionary<string, Func<Texture>>();
        private static readonly Dictionary<string, Texture> cache = new Dictionary<string, Texture>();

        static IconRegistry()
        {
            AddType("GameObject", typeof(GameObject));
            AddBuiltin("Folder", "Folder Icon");
            AddBuiltin("Prefab", "Prefab Icon");
            AddType("Scene", typeof(SceneAsset));
            AddType("RectTransform", typeof(RectTransform));
            AddType("Canvas", typeof(Canvas));

            AddType("Camera", typeof(Camera));
            AddType("Light", typeof(Light));
            AddType("Terrain", typeof(Terrain));
            AddType("ParticleSystem", typeof(ParticleSystem));
            AddType("Animator", typeof(Animator));

            AddType("AudioSource", typeof(AudioSource));
            AddType("AudioListener", typeof(AudioListener));
            AddType("AudioClip", typeof(AudioClip));

            AddType("Rigidbody", typeof(Rigidbody));
            AddType("BoxCollider", typeof(BoxCollider));
            AddType("SphereCollider", typeof(SphereCollider));
            AddType("CapsuleCollider", typeof(CapsuleCollider));
            AddType("MeshCollider", typeof(MeshCollider));

            AddType("Script", typeof(MonoScript));
            AddType("Material", typeof(Material));
            AddType("Shader", typeof(Shader));
            AddType("Texture", typeof(Texture2D));
            AddType("Font", typeof(Font));
            AddBuiltin("Favorite", "Favorite Icon");
        }

        public static IReadOnlyList<string> Ids => ids;

        public static Texture Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id.StartsWith(LetterIcon.Prefix) && id.Length == LetterIcon.Prefix.Length + 1)
            {
                if (cache.TryGetValue(id, out var letter) && letter != null) return letter;
                letter = LetterIcon.Create(id[LetterIcon.Prefix.Length]);
                cache[id] = letter;
                return letter;
            }
            if (!sources.TryGetValue(id, out var source)) return null;
            if (cache.TryGetValue(id, out var tex) && tex != null) return tex;
            tex = source();
            cache[id] = tex;
            return tex;
        }

        private static void AddType(string id, Type type) =>
            Add(id, () => EditorGUIUtility.ObjectContent(null, type).image);

        private static void AddBuiltin(string id, string iconName) =>
            Add(id, () => EditorGUIUtility.IconContent(iconName).image);

        private static void Add(string id, Func<Texture> source)
        {
            ids.Add(id);
            sources[id] = source;
        }
    }
}
