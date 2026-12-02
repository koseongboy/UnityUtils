using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Right-aligned component icons on each hierarchy row. Alt-click opens a floating inspector.
    [InitializeOnLoad]
    public static class ComponentMinimap
    {
        private const string PrefKey = "KoSeongBoy.UnityUtils.ComponentMinimap";
        private const string MenuPath = "Tools/UnityUtils/Hierarchy/Component Minimap";
        private const float IconSize = 14f;
        private const float Spacing = 2f;
        private const float NameOffset = 18f;

        private static readonly List<Component> buffer = new List<Component>();
        private static GUIStyle iconStyle;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static ComponentMinimap()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnItemGUI;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            EditorApplication.RepaintHierarchyWindow();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        // True when the point lies over one of the row's minimap icons.
        public static bool IsOverIcon(int instanceId, Rect rect, Vector2 mouse)
        {
            if (!Enabled || !rect.Contains(mouse)) return false;
            if (!(EditorUtility.EntityIdToObject(instanceId) is GameObject go)) return false;
            return Layout(go, rect, out _, out var rects) && FindIndex(rects, mouse) >= 0;
        }

        private static void OnItemGUI(int instanceId, Rect rect)
        {
            if (!Enabled) return;
            var e = Event.current;
            if (e.type != EventType.Repaint && e.type != EventType.MouseDown) return;
            if (!(EditorUtility.EntityIdToObject(instanceId) is GameObject go)) return;
            if (!Layout(go, rect, out var comps, out var rects)) return;

            if (e.type == EventType.MouseDown)
            {
                if (e.button != 0 || !e.alt) return;
                int hit = FindIndex(rects, e.mousePosition);
                if (hit < 0) return;
                e.Use();
                ComponentWindow.Open(comps[hit], GUIUtility.GUIToScreenPoint(e.mousePosition));
                return;
            }

            iconStyle ??= new GUIStyle { imagePosition = ImagePosition.ImageOnly, alignment = TextAnchor.MiddleCenter };
            var prev = GUI.color;
            for (int i = 0; i < comps.Count; i++)
            {
                var c = comps[i];
                var icon = EditorGUIUtility.ObjectContent(c, c.GetType()).image;
                if (icon == null) continue;
                GUI.color = IsDisabled(c) ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
                GUI.Label(rects[i], new GUIContent(icon, ObjectNames.NicifyVariableName(c.GetType().Name)), iconStyle);
            }
            GUI.color = prev;
        }

        // Fills rects right-to-left; components that do not fit next to the name are dropped.
        private static bool Layout(GameObject go, Rect row, out List<Component> comps, out List<Rect> rects)
        {
            comps = new List<Component>();
            rects = new List<Rect>();

            go.GetComponents(buffer);
            foreach (var c in buffer)
                if (c != null && !(c is Transform)) comps.Add(c);
            buffer.Clear();
            if (comps.Count == 0) return false;

            float nameWidth = EditorStyles.label.CalcSize(new GUIContent(go.name)).x;
            float left = row.x + NameOffset + nameWidth + 8f;
            float step = IconSize + Spacing;
            int max = Mathf.Min(comps.Count, Mathf.FloorToInt((row.xMax - 4f - left) / step));
            if (max <= 0) return false;

            if (comps.Count > max) comps.RemoveRange(max, comps.Count - max);
            float y = row.y + (row.height - IconSize) * 0.5f;
            // Keep component order left-to-right while anchoring the group to the right edge.
            float x = row.xMax - 4f - comps.Count * step + Spacing;
            for (int i = 0; i < comps.Count; i++)
                rects.Add(new Rect(x + i * step, y, IconSize, IconSize));
            return true;
        }

        private static int FindIndex(List<Rect> rects, Vector2 mouse)
        {
            for (int i = 0; i < rects.Count; i++)
                if (rects[i].Contains(mouse)) return i;
            return -1;
        }

        public static bool IsDisabled(Component c)
        {
            if (c is Behaviour b) return !b.enabled;
            if (c is Renderer r) return !r.enabled;
            if (c is Collider col) return !col.enabled;
            return false;
        }
    }
}
