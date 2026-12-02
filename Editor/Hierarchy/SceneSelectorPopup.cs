using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KoSeongBoy.UnityUtils
{
    // Lists every scene asset in the project with search and favorites.
    public class SceneSelectorPopup : PopupWindowContent
    {
        private class Entry
        {
            public string guid;
            public string path;
            public string name;
        }

        private const float RowHeight = 22f;
        private const float Width = 320f;
        private const float Height = 380f;

        private readonly List<Entry> entries = new List<Entry>();
        private string search = "";
        private Vector2 scroll;
        private bool focusPending = true;

        public SceneSelectorPopup()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                entries.Add(new Entry { guid = guid, path = path, name = System.IO.Path.GetFileNameWithoutExtension(path) });
            }
        }

        public override Vector2 GetWindowSize() => new Vector2(Width, Height);

        public override void OnGUI(Rect rect)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                editorWindow.Close();
                return;
            }

            GUI.SetNextControlName("SceneSearch");
            search = EditorGUI.TextField(new Rect(6, 6, Width - 12, 18), search, EditorStyles.toolbarSearchField);
            if (focusPending && e.type == EventType.Repaint)
            {
                EditorGUI.FocusTextInControl("SceneSearch");
                focusPending = false;
            }

            var activePath = SceneManager.GetActiveScene().path;
            var shown = entries
                .Where(x => string.IsNullOrEmpty(search) || x.name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0
                    || x.path.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(x => SceneFavorites.Contains(x.guid))
                .ThenBy(x => x.name, System.StringComparer.OrdinalIgnoreCase)
                .ToList();

            var area = new Rect(0, 30, Width, Height - 30);
            var content = new Rect(0, 0, Width - 16, Mathf.Max(shown.Count, 1) * RowHeight);
            scroll = GUI.BeginScrollView(area, scroll, content);

            if (shown.Count == 0)
                GUI.Label(new Rect(8, 4, Width - 24, 18), "No scenes found");

            for (int i = 0; i < shown.Count; i++)
            {
                var entry = shown[i];
                var row = new Rect(0, i * RowHeight, Width - 16, RowHeight);
                bool hover = row.Contains(e.mousePosition);
                if (hover && e.type == EventType.Repaint) EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.1f));

                bool fav = SceneFavorites.Contains(entry.guid);
                var star = new Rect(row.x + 4, row.y + 2, 18, 18);
                if (GUI.Button(star, new GUIContent(fav ? "\u2605" : "\u2606", fav ? "Remove favorite" : "Add favorite"), EditorStyles.label))
                {
                    SceneFavorites.Toggle(entry.guid);
                    GUIUtility.ExitGUI();
                }

                var label = new Rect(star.xMax + 2, row.y, row.width - star.xMax - 4, row.height);
                var style = entry.path == activePath ? EditorStyles.boldLabel : EditorStyles.label;
                GUI.Label(label, new GUIContent(entry.name, entry.path), style);

                if (e.type == EventType.MouseDown && e.button == 0 && label.Contains(e.mousePosition))
                {
                    e.Use();
                    var path = entry.path;
                    editorWindow.Close();
                    EditorApplication.delayCall += () => OpenScene(path);
                    return;
                }
            }

            GUI.EndScrollView();
        }

        private static void OpenScene(string path)
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
    }
}
