using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KoSeongBoy.UnityUtils
{
    // Turns the scene header row's name into a dropdown that lists all project scenes.
    [InitializeOnLoad]
    public static class HierarchySceneSelector
    {
        private const float NameOffset = 18f;
        private const float ArrowWidth = 14f;

        private static GUIStyle nameStyle;

        static HierarchySceneSelector()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnItemGUI;
        }

        private static void OnItemGUI(int instanceId, Rect rect)
        {
            if (!UtilsSettings.IsEnabled(UtilsFeature.SceneSelector)) return;
            var e = Event.current;
            if (e.type != EventType.Repaint && e.type != EventType.MouseDown) return;
            if (!TryGetScene(instanceId, out var scene)) return;

            nameStyle ??= new GUIStyle(EditorStyles.boldLabel);
            var name = string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name;
            float nameWidth = nameStyle.CalcSize(new GUIContent(name + (scene.isDirty ? "*" : ""))).x;
            var hit = new Rect(rect.x + NameOffset, rect.y, nameWidth + ArrowWidth + 4f, rect.height);

            if (e.type == EventType.Repaint)
            {
                var arrow = new Rect(hit.xMax - ArrowWidth, rect.y, ArrowWidth, rect.height);
                GUI.Label(arrow, new GUIContent("\u25BE", "Switch scene"), EditorStyles.centeredGreyMiniLabel);
                if (hit.Contains(e.mousePosition))
                    GUI.Label(hit, new GUIContent("", scene.path));
                return;
            }

            if (e.button == 0 && !e.alt && hit.Contains(e.mousePosition))
            {
                e.Use();
                PopupWindow.Show(hit, new SceneSelectorPopup());
            }
        }

        private static bool TryGetScene(int instanceId, out Scene result)
        {
            result = default;
            if (EditorUtility.EntityIdToObject(instanceId) != null) return false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.handle == instanceId)
                {
                    result = s;
                    return true;
                }
            }
            return false;
        }
    }
}
