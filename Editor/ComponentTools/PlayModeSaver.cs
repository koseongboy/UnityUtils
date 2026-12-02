using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Keeps component values captured in Play Mode. Prefab instances are written to the prefab asset immediately;
    // everything else is re-applied to the scene objects after returning to Edit Mode.
    [InitializeOnLoad]
    public static class PlayModeSaver
    {
        private const string Key = "KoSeongBoy.UnityUtils.PlayModeSaves";

        [Serializable]
        private class Entry
        {
            public string id;
            public string json;
            public string owner;
            public string typeName;
            public bool added;
            public bool done;
        }

        [Serializable]
        private class Store
        {
            public List<Entry> entries = new List<Entry>();
        }

        // Components that existed when Play Mode started; anything else was added at runtime.
        private static HashSet<int> initial;

        static PlayModeSaver()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += () =>
            {
                if (EditorApplication.isPlaying && initial == null) Snapshot();
            };
        }

        // Taken lazily: statics are wiped by the domain reload that happens when entering Play Mode.
        private static void Snapshot()
        {
            initial = new HashSet<int>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                initial.Add(c.GetInstanceID());
        }

        private static Store Load()
        {
            var raw = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(raw)) return new Store();
            try { return JsonUtility.FromJson<Store>(raw) ?? new Store(); }
            catch (Exception) { return new Store(); }
        }

        private static void Persist(Store store) =>
            SessionState.SetString(Key, store.entries.Count == 0 ? "" : JsonUtility.ToJson(store));

        private static bool IsAdded(Component c) => initial != null && !initial.Contains(c.GetInstanceID());

        private static string IdOf(Component c) =>
            IsAdded(c) ? "rt:" + c.GetInstanceID() : CompKey(c);

        // Scene path + sibling indices: unlike GlobalObjectId, identical in Edit and Play Mode (also for prefab instances).
        private static string PathKey(GameObject go)
        {
            var indices = new List<string>();
            for (var t = go.transform; t != null; t = t.parent) indices.Insert(0, t.GetSiblingIndex().ToString());
            return go.scene.path + "|" + string.Join("/", indices.ToArray());
        }

        private static string CompKey(Component c)
        {
            var type = c.GetType();
            var all = c.gameObject.GetComponents(type);
            return PathKey(c.gameObject) + "#" + type.FullName + "#" + Array.IndexOf(all, c);
        }

        private static GameObject FromPathKey(string key)
        {
            var parts = key.Split('|');
            if (parts.Length != 2) return null;
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (scene.path != parts[0]) continue;
                Transform node = null;
                var roots = scene.GetRootGameObjects();
                foreach (var part in parts[1].Split('/'))
                {
                    if (!int.TryParse(part, out var index)) return null;
                    if (node == null)
                    {
                        if (index >= roots.Length) return null;
                        node = roots[index].transform;
                    }
                    else
                    {
                        if (index >= node.childCount) return null;
                        node = node.GetChild(index);
                    }
                }
                return node != null ? node.gameObject : null;
            }
            return null;
        }

        private static Component FromCompKey(string key, string typeName)
        {
            var parts = key.Split('#');
            var type = Type.GetType(typeName);
            if (parts.Length != 3 || type == null || !int.TryParse(parts[2], out var ordinal)) return null;
            var go = FromPathKey(parts[0]);
            if (go == null) return null;
            var all = go.GetComponents(type);
            return ordinal < all.Length ? all[ordinal] : null;
        }

        // True while the saved snapshot still matches the live values.
        public static bool IsSaved(Component component)
        {
            if (component == null) return false;
            var id = IdOf(component);
            var entry = Load().entries.Find(e => e.id == id);
            return entry != null && entry.json == EditorJsonUtility.ToJson(component);
        }

        public static void Save(Component component)
        {
            if (component == null || !EditorApplication.isPlaying) return;
            bool added = IsAdded(component);
            var entry = new Entry
            {
                id = IdOf(component),
                json = EditorJsonUtility.ToJson(component),
                owner = PathKey(component.gameObject),
                typeName = component.GetType().AssemblyQualifiedName,
                added = added,
            };
            entry.done = TrySaveToPrefab(component, added);

            var store = Load();
            store.entries.RemoveAll(e => e.id == entry.id);
            store.entries.Add(entry);
            Persist(store);
        }

        private static bool TrySaveToPrefab(Component component, bool added)
        {
            try
            {
                if (!added)
                {
                    var source = FindSource(component) as Component;
                    if (source == null) return false;
                    CopyValues(component, source);
                    EditorUtility.SetDirty(source);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[UnityUtils] Saved {component.GetType().Name} to prefab '{AssetDatabase.GetAssetPath(source)}'.", component);
                    return true;
                }
                return AddToPrefab(component);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[UnityUtils] Prefab save failed: " + ex.Message);
                return false;
            }
        }

        [Serializable]
        private class Links
        {
            public List<string> keys = new List<string>();
            public List<string> values = new List<string>();
        }

        private const string LinkKey = "KoSeongBoy.UnityUtils.PrefabLinks";
        private static Dictionary<string, string> links;

        // Scene objects lose their prefab connection in Play Mode, so the links are recorded before entering it.
        private static void RecordLinks()
        {
            var data = new Links();
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(go)) continue;
                AddLink(data, go);
                foreach (var c in go.GetComponents<Component>()) if (c != null) AddLink(data, c);
            }
            SessionState.SetString(LinkKey, JsonUtility.ToJson(data));
            links = null;
        }

        private static void AddLink(Links data, UnityEngine.Object o)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(o);
            if (source == null || !EditorUtility.IsPersistent(source)) return;
            data.keys.Add(KeyOf(o));
            data.values.Add(GlobalObjectId.GetGlobalObjectIdSlow(source).ToString());
        }

        private static string KeyOf(UnityEngine.Object o) =>
            o is Component c ? CompKey(c) : PathKey((GameObject)o);

        // The prefab asset counterpart of a scene object, or null when it is not a prefab instance.
        private static UnityEngine.Object FindSource(UnityEngine.Object o)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(o))
            {
                var direct = PrefabUtility.GetCorrespondingObjectFromSource(o);
                if (direct != null) return direct;
            }

            if (links == null)
            {
                links = new Dictionary<string, string>();
                try
                {
                    var data = JsonUtility.FromJson<Links>(SessionState.GetString(LinkKey, ""));
                    if (data != null)
                        for (int i = 0; i < data.keys.Count; i++) links[data.keys[i]] = data.values[i];
                }
                catch (Exception) { }
            }
            if (!links.TryGetValue(KeyOf(o), out var value)) return null;
            return GlobalObjectId.TryParse(value, out var gid) ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) : null;
        }

        private static bool AddToPrefab(Component component)
        {
            var sourceGo = FindSource(component.gameObject) as GameObject;
            if (sourceGo == null) return false;
            var path = AssetDatabase.GetAssetPath(sourceGo);
            if (string.IsNullOrEmpty(path)) return false;

            var indices = new List<int>();
            for (var t = sourceGo.transform; t.parent != null; t = t.parent) indices.Insert(0, t.GetSiblingIndex());

            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var node = contents.transform;
                foreach (var i in indices) node = node.GetChild(i);
                var created = node.gameObject.AddComponent(component.GetType());
                CopyValues(component, created);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            Debug.Log($"[UnityUtils] Added {component.GetType().Name} to prefab '{path}'.", component);
            return true;
        }

        // Copies serialized values, skipping fields that reference scene objects (they cannot live in an asset).
        private static void CopyValues(Component from, Component to)
        {
            var src = new SerializedObject(from);
            var dst = new SerializedObject(to);
            var prop = src.GetIterator();
            bool enter = true;
            while (prop.NextVisible(enter))
            {
                enter = false;
                if (prop.name == "m_Script" || prop.name == "m_GameObject") continue;
                if (HasSceneReference(prop)) continue;
                dst.CopyFromSerializedProperty(prop);
            }
            dst.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool HasSceneReference(SerializedProperty prop)
        {
            var it = prop.Copy();
            var end = prop.GetEndProperty();
            bool enter = true;
            do
            {
                if (it.propertyType == SerializedPropertyType.ObjectReference
                    && it.objectReferenceValue != null && !EditorUtility.IsPersistent(it.objectReferenceValue))
                    return true;
                enter = it.propertyType != SerializedPropertyType.String;
            }
            while (it.Next(enter) && !SerializedProperty.EqualContents(it, end));
            return false;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) { RecordLinks(); return; }
            if (change != PlayModeStateChange.EnteredEditMode) return;
            initial = null;

            var store = Load();
            if (store.entries.Count == 0) return;
            Persist(new Store());

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Play Mode Values");
            var group = Undo.GetCurrentGroup();

            foreach (var entry in store.entries)
            {
                if (entry.done) continue;
                var target = Resolve(entry);
                if (target == null) continue;

                Undo.RecordObject(target, "Apply Play Mode Values");
                EditorJsonUtility.FromJsonOverwrite(entry.json, target);
                EditorUtility.SetDirty(target);
                if (target.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            }

            Undo.CollapseUndoOperations(group);
        }

        // Existing components are found by id; runtime-added ones are created on their (persistent) owner.
        private static Component Resolve(Entry entry)
        {
            if (!entry.added) return FromCompKey(entry.id, entry.typeName);

            var owner = FromPathKey(entry.owner);
            var type = Type.GetType(entry.typeName);
            if (owner == null || type == null) return null;
            return Undo.AddComponent(owner, type);
        }
    }
}
