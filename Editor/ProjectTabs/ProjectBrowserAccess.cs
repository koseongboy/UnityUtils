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
        public static bool IsAvailable => BrowserType != null;

        // Horizontal range of the dock tab strip not used by tabs or the lock/menu buttons.
        public static bool TryGetTabStripFreeRange(EditorWindow window, out float left, out float right)
        {
            left = 0f;
            right = 0f;
            try
            {
                var parent = typeof(EditorWindow).GetField("m_Parent", Any)?.GetValue(window);
                if (parent == null) return false;
                var type = parent.GetType();
                var total = type.GetField("m_TotalTabWidth", Any)?.GetValue(parent);
                var area = type.GetField("m_TabAreaRect", Any)?.GetValue(parent);
                if (!(total is float width) || !(area is Rect rect) || rect.width <= 0f) return false;

                left = rect.x + width + 8f;
                right = rect.xMax;
                return right > left + 60f;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void SetSearch(EditorWindow window, string text)
        {
            try { BrowserType?.GetMethod("SetSearch", Any, null, new[] { typeof(string) }, null)?.Invoke(window, new object[] { text }); }
            catch (Exception e) { Debug.LogWarning($"[ProjectTabs] Search failed: {e.Message}"); }
        }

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

        // Unity 6000.3 takes EntityId where older versions take int; build the right type by reflection.
        private static object ToId(Object obj, Type idType)
        {
            if (idType == typeof(int)) return obj.GetInstanceID();
            var getter = typeof(Object).GetMethod("GetEntityId", Any, null, Type.EmptyTypes, null);
            return getter?.Invoke(obj, null);
        }

        public static bool Navigate(EditorWindow window, string folderPath)
        {
            var folder = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
            if (folder == null) return false;

            try
            {
                if (window != null && BrowserType != null)
                {
                    foreach (var method in BrowserType.GetMethods(Any))
                    {
                        if (method.Name != "SetFolderSelection") continue;
                        var ps = method.GetParameters();
                        if (ps.Length != 2 || !ps[0].ParameterType.IsArray) continue;
                        var elem = ps[0].ParameterType.GetElementType();
                        var id = ToId(folder, elem);
                        if (id == null) continue;
                        var arr = Array.CreateInstance(elem, 1);
                        arr.SetValue(id, 0);
                        method.Invoke(window, new object[] { arr, true });
                        window.Repaint();
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ProjectTabs] Navigation failed: {e.Message}");
            }

            Selection.activeObject = folder;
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
