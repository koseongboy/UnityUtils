using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Hierarchy icon/color styling. Alt-click a row to open the palette.
    [InitializeOnLoad]
    public static class HierarchyStyler
    {
        private static readonly Dictionary<Object, string> keyCache = new Dictionary<Object, string>();

        static HierarchyStyler()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnItemGUI;
            EditorApplication.hierarchyChanged += keyCache.Clear;
            EditorSceneManager.sceneSaved += _ => keyCache.Clear();
            EditorSceneManager.sceneOpened += (_, __) => keyCache.Clear();
        }

        private static void OnItemGUI(int instanceId, Rect rect)
        {
            if (!UtilsSettings.IsEnabled(UtilsFeature.HierarchyStyle)) return;
            var e = Event.current;
            var iconRect = new Rect(rect.x, rect.y, 16f, 16f);

            if (e.type == EventType.MouseDown && e.button == 0 && e.alt && e.mousePosition.x >= iconRect.x
                && rect.Contains(e.mousePosition)
                && !ComponentMinimap.IsOverIcon(instanceId, rect, e.mousePosition))
            {
                if (EditorUtility.EntityIdToObject(instanceId) is GameObject clicked)
                {
                    OpenPalette(clicked, iconRect);
                    e.Use();
                }
                return;
            }

            if (e.type != EventType.Repaint) return;

            var go = EditorUtility.EntityIdToObject(instanceId) as GameObject;
            if (go == null) return;

            var key = GetKey(go);
            if (key == null || !StyleData.instance.TryGet(StyleDomain.SceneObject, key, out var style)) return;

            var icon = IconRegistry.Get(style.iconId);
            if (icon == null && !style.hasColor) return;
            if (icon == null) icon = EditorGUIUtility.ObjectContent(go, typeof(GameObject)).image;
            if (icon == null) return;

            // Cover the built-in icon, then draw ours on top.
            EditorGUI.DrawRect(iconRect, RowBackground(instanceId, rect));
            var prev = GUI.color;
            GUI.color = style.hasColor ? style.color : Color.white;
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            GUI.color = prev;
        }

        private static void OpenPalette(GameObject clicked, Rect iconRect)
        {
            var targets = Selection.Contains(clicked) ? Selection.gameObjects : new[] { clicked };
            var keys = targets.Select(GetKey).Where(k => k != null).ToList();
            if (keys.Count == 0) return;

            StyleData.instance.TryGet(StyleDomain.SceneObject, keys[0], out var current);

            PopupWindow.Show(iconRect, new PalettePopup(
                current,
                color => Apply(keys, null, false, color, color == null),
                icon => Apply(keys, icon, icon == null, null, false)));
        }

        private static void Apply(List<string> keys, string icon, bool clearIcon, Color? color, bool clearColor)
        {
            var data = StyleData.instance;
            foreach (var key in keys)
                data.Apply(StyleDomain.SceneObject, key, icon, clearIcon, color, clearColor);
            data.Persist();
            EditorApplication.RepaintHierarchyWindow();
        }

        internal static string GetKey(Object obj)
        {
            if (obj == null) return null;
            if (keyCache.TryGetValue(obj, out var cached)) return cached;

            var gid = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            // identifierType 0 means the object is not saved yet and has no stable id.
            var key = gid.identifierType != 0 ? gid.ToString() : null;
            keyCache[obj] = key;
            return key;
        }

        private static Color RowBackground(int instanceId, Rect rect)
        {
            bool pro = EditorGUIUtility.isProSkin;
            bool selected = Selection.Contains(EditorUtility.EntityIdToObject(instanceId));
            bool focused = EditorWindow.focusedWindow != null
                && EditorWindow.focusedWindow.GetType().Name == "SceneHierarchyWindow";

            if (selected)
            {
                if (focused) return pro ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.23f, 0.45f, 0.69f);
                return pro ? new Color(0.30f, 0.30f, 0.30f) : new Color(0.68f, 0.68f, 0.68f);
            }

            if (rect.Contains(Event.current.mousePosition))
                return pro ? new Color(0.27f, 0.27f, 0.27f) : new Color(0.70f, 0.70f, 0.70f);

            return pro ? new Color(0.22f, 0.22f, 0.22f) : new Color(0.78f, 0.78f, 0.78f);
        }
    }
}
