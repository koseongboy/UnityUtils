using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Multi-component clipboard, persisted in SessionState so it survives domain reloads.
    public static class ComponentClipboard
    {
        private const string Key = "KoSeongBoy.UnityUtils.ComponentClipboard";

        [Serializable]
        private class Entry
        {
            public string id;
            public string owner;
            public string typeName;
            public string json;
        }

        [Serializable]
        private class Store
        {
            public List<Entry> entries = new List<Entry>();
        }

        private static Store Load()
        {
            var raw = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(raw)) return new Store();
            try { return JsonUtility.FromJson<Store>(raw) ?? new Store(); }
            catch (Exception) { return new Store(); }
        }

        private static void Save(Store store) =>
            SessionState.SetString(Key, store.entries.Count == 0 ? "" : JsonUtility.ToJson(store));

        private static string IdOf(UnityEngine.Object o) => GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();

        public static bool Contains(Component component)
        {
            if (component == null) return false;
            var id = IdOf(component);
            return Load().entries.Exists(e => e.id == id);
        }

        public static bool HasAny => Load().entries.Count > 0;

        public static void Clear() => SessionState.SetString(Key, "");

        public static void Toggle(Component component)
        {
            if (component == null) return;
            var store = Load();
            var id = IdOf(component);
            if (store.entries.RemoveAll(e => e.id == id) == 0)
            {
                store.entries.Add(new Entry
                {
                    id = id,
                    owner = IdOf(component.gameObject),
                    typeName = component.GetType().AssemblyQualifiedName,
                    json = EditorJsonUtility.ToJson(component),
                });
            }
            Save(store);
        }

        // Count of clipboard components that can be pasted onto the target.
        public static int PasteableCount(GameObject target)
        {
            if (target == null || EditorApplication.isPlaying) return 0;
            var store = Load();
            if (store.entries.Count == 0) return 0;
            var targetId = IdOf(target);
            return store.entries.Exists(e => e.owner != targetId) ? store.entries.Count : 0;
        }

        public static void PasteInto(GameObject target)
        {
            if (target == null) return;
            var store = Load();
            if (store.entries.Count == 0) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Paste Components");
            var group = Undo.GetCurrentGroup();

            foreach (var entry in store.entries)
            {
                var type = Type.GetType(entry.typeName);
                if (type == null) continue;

                if (type == typeof(Transform) || type == typeof(RectTransform))
                {
                    Undo.RecordObject(target.transform, "Paste Transform Values");
                    var existing = target.transform;
                    if (existing.GetType() == type) PasteValues(existing, entry);
                    continue;
                }

                var source = GlobalObjectId.TryParse(entry.id, out var gid)
                    ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as Component
                    : null;

                if (source != null && UnityEditorInternal.ComponentUtility.CopyComponent(source))
                {
                    if (UnityEditorInternal.ComponentUtility.PasteComponentAsNew(target)) continue;
                }

                var added = Undo.AddComponent(target, type);
                if (added != null) EditorJsonUtility.FromJsonOverwrite(entry.json, added);
            }

            Undo.CollapseUndoOperations(group);
            Save(new Store());
        }

        private static void PasteValues(Component destination, Entry entry)
        {
            EditorJsonUtility.FromJsonOverwrite(entry.json, destination);
            EditorUtility.SetDirty(destination);
        }
    }
}
