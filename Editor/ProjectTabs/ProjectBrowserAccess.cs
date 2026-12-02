using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    // Defensive reflection over UnityEditor.ProjectBrowser; every member is optional.
    public static class ProjectBrowserAccess
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public static readonly Type BrowserType = typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");

        private static readonly FieldInfo searchFilterField = BrowserType?.GetField("m_SearchFilter", Any);
        private static readonly MethodInfo setFolderSelection = BrowserType?.GetMethod("SetFolderSelection", Any, null, new[] { typeof(int[]), typeof(bool) }, null);
        private static readonly MethodInfo showFolderContents =
            typeof(Editor).Assembly.GetType("UnityEditor.ProjectWindowUtil")?.GetMethod("ShowFolderContents", Any, null, new[] { typeof(int), typeof(bool) }, null);

        public static bool IsAvailable => BrowserType != null;

        public static Object[] FindWindows()
        {
            return BrowserType == null ? Array.Empty<Object>() : Resources.FindObjectsOfTypeAll(BrowserType);
        }

        // Returns the single selected folder path of the window, or null (search mode, one-column layout, unknown).
        public static string GetCurrentFolder(EditorWindow window)
        {
            try
            {
                var filter = searchFilterField?.GetValue(window);
                if (filter == null) return null;

                var folders = GetMember(filter, "folders") as string[];
                if (folders == null || folders.Length != 1) return null;
                return AssetDatabase.IsValidFolder(folders[0]) ? folders[0] : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static bool Navigate(EditorWindow window, string folderPath)
        {
            try
            {
                var folder = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
                if (folder == null) return false;
                int id = folder.GetInstanceID();

                if (setFolderSelection != null && window != null)
                {
                    setFolderSelection.Invoke(window, new object[] { new[] { id }, true });
                    window.Repaint();
                    return true;
                }

                if (showFolderContents != null)
                {
                    showFolderContents.Invoke(null, new object[] { id, true });
                    return true;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ProjectTabs] Navigation failed: {e.Message}");
            }

            // Public fallback: at least select the folder.
            var asset = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
            if (asset == null) return false;
            Selection.activeObject = asset;
            return true;
        }

        private static object GetMember(object target, string name)
        {
            var type = target.GetType();
            var field = type.GetField(name, Any);
            if (field != null) return field.GetValue(target);
            var prop = type.GetProperty(name, Any);
            return prop?.GetValue(target);
        }
    }
}
