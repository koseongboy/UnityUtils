using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Keeps component values captured in Play Mode and re-applies them after returning to Edit Mode.
    [InitializeOnLoad]
    public static class PlayModeSaver
    {
        private const string Key = "KoSeongBoy.UnityUtils.PlayModeSaves";

        [Serializable]
        private class Entry
        {
            public string id;
            public string json;
        }

        [Serializable]
        private class Store
        {
            public List<Entry> entries = new List<Entry>();
        }

        static PlayModeSaver()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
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

        public static bool IsSaved(Component component)
        {
            if (component == null) return false;
            var id = GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
            return Load().entries.Exists(e => e.id == id);
        }

        public static void Save(Component component)
        {
            if (component == null || !EditorApplication.isPlaying) return;
            var id = GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
            var store = Load();
            store.entries.RemoveAll(e => e.id == id);
            store.entries.Add(new Entry { id = id, json = EditorJsonUtility.ToJson(component) });
            Persist(store);
            ApplyToPrefabNow(component);
        }

        // Prefab instances can be written to their asset immediately, even in Play Mode.
        private static void ApplyToPrefabNow(Component component)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(component)) return;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(component);
            if (source == null) return;
            var path = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                PrefabUtility.ApplyObjectOverride(component, path, InteractionMode.AutomatedAction);
                AssetDatabase.SaveAssets();
                Debug.Log($"[UnityUtils] Saved {component.GetType().Name} to prefab '{path}'.", component);
            }
            catch (Exception ex) { Debug.LogWarning("[UnityUtils] Prefab save failed: " + ex.Message); }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            var store = Load();
            if (store.entries.Count == 0) return;
            Persist(new Store());

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Play Mode Values");
            var group = Undo.GetCurrentGroup();

            foreach (var entry in store.entries)
            {
                if (!GlobalObjectId.TryParse(entry.id, out var gid)) continue;
                var target = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as Component;
                if (target == null) continue;

                Undo.RecordObject(target, "Apply Play Mode Values");
                EditorJsonUtility.FromJsonOverwrite(entry.json, target);
                EditorUtility.SetDirty(target);
                if (target.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            }

            Undo.CollapseUndoOperations(group);
        }
    }
}
