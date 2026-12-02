using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Project window icon/color styling. Alt-click an asset or folder to open the palette.
    [InitializeOnLoad]
    public static class ProjectStyler
    {
        static ProjectStyler()
        {
            EditorApplication.projectWindowItemOnGUI += OnItemGUI;
        }

        private static void OnItemGUI(string guid, Rect rect)
        {
            if (!UtilsSettings.IsEnabled(UtilsFeature.ProjectStyle)) return;
            var e = Event.current;
            bool grid = rect.height > 24f;

            if (e.type == EventType.MouseDown && e.button == 0 && e.alt && rect.Contains(e.mousePosition))
            {
                OpenPalette(guid, rect, grid);
                e.Use();
                return;
            }

            if (e.type != EventType.Repaint) return;

            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return;

            bool isFolder = AssetDatabase.IsValidFolder(path);
            StyleData.instance.TryGet(StyleDomain.Asset, guid, out var style);

            string iconId = style?.iconId;
            bool hasColor = style != null && style.hasColor;
            if (string.IsNullOrEmpty(iconId) && isFolder && AutoFolderIcons.Enabled)
                iconId = AutoFolderIcons.GetIconId(guid, path);

            var icon = IconRegistry.Get(iconId);
            if (icon == null && !hasColor) return;

            var color = hasColor ? style.color : Color.white;
            var baseIcon = AssetDatabase.GetCachedIcon(path);
            var prev = GUI.color;

            Rect iconRect;
            if (grid)
            {
                float size = Mathf.Min(rect.width, rect.height - 14f);
                iconRect = new Rect(rect.x + (rect.width - size) * 0.5f, rect.y, size, size);
            }
            else
            {
                float size = Mathf.Min(rect.height, 16f);
                iconRect = new Rect(rect.x, rect.y, size, size);
            }

            if (isFolder)
            {
                if (hasColor && baseIcon != null) DrawIcon(iconRect, baseIcon, color, grid, guid, rect);
                if (icon != null)
                {
                    float badge = iconRect.width * (grid ? 0.5f : 0.6f);
                    var badgeRect = new Rect(iconRect.xMax - badge, iconRect.yMax - badge, badge, badge);
                    GUI.color = hasColor ? Color.Lerp(Color.white, color, 0.5f) : Color.white;
                    GUI.DrawTexture(badgeRect, icon, ScaleMode.ScaleToFit);
                }
            }
            else
            {
                DrawIcon(iconRect, icon != null ? icon : baseIcon, color, grid, guid, rect);
            }

            GUI.color = prev;
        }

        private static void DrawIcon(Rect iconRect, Texture icon, Color color, bool grid, string guid, Rect row)
        {
            if (icon == null) return;
            // List view needs the built-in icon covered; in grid view opaque pixels overdraw it.
            if (!grid) EditorGUI.DrawRect(iconRect, RowBackground(guid, row));
            GUI.color = color;
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
        }

        private static void OpenPalette(string guid, Rect rect, bool grid)
        {
            if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid))) return;

            var keys = new List<string>();
            var selected = Selection.assetGUIDs;
            if (Array.IndexOf(selected, guid) >= 0) keys.AddRange(selected);
            else keys.Add(guid);

            StyleData.instance.TryGet(StyleDomain.Asset, guid, out var current);
            var anchor = grid ? rect : new Rect(rect.x, rect.y, 16f, 16f);

            PopupWindow.Show(anchor, new PalettePopup(
                current,
                color => Apply(keys, null, false, color, color == null),
                icon => Apply(keys, icon, icon == null, null, false)));
        }

        private static void Apply(List<string> keys, string icon, bool clearIcon, Color? color, bool clearColor)
        {
            var data = StyleData.instance;
            foreach (var key in keys)
                data.Apply(StyleDomain.Asset, key, icon, clearIcon, color, clearColor);
            data.Persist();
            EditorApplication.RepaintProjectWindow();
        }

        private static Color RowBackground(string guid, Rect row)
        {
            bool pro = EditorGUIUtility.isProSkin;
            bool selected = Array.IndexOf(Selection.assetGUIDs, guid) >= 0;
            bool focused = EditorWindow.focusedWindow != null
                && EditorWindow.focusedWindow.GetType().Name == "ProjectBrowser";

            if (selected)
            {
                if (focused) return pro ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.23f, 0.45f, 0.69f);
                return pro ? new Color(0.30f, 0.30f, 0.30f) : new Color(0.68f, 0.68f, 0.68f);
            }

            if (row.Contains(Event.current.mousePosition))
                return pro ? new Color(0.27f, 0.27f, 0.27f) : new Color(0.70f, 0.70f, 0.70f);

            return pro ? new Color(0.22f, 0.22f, 0.22f) : new Color(0.78f, 0.78f, 0.78f);
        }
    }
}
