using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Floating utility window that shows a single component's inspector.
    public class ComponentInspectorWindow : EditorWindow
    {
        [SerializeField] private Component target;
        private Editor editor;
        private Vector2 scroll;

        public static void Open(Component component)
        {
            if (component == null) return;
            var window = CreateInstance<ComponentInspectorWindow>();
            window.target = component;
            window.titleContent = new GUIContent(component.GetType().Name);
            window.minSize = new Vector2(280, 120);
            window.position = new Rect(Event.current != null ? GUIUtility.GUIToScreenPoint(Event.current.mousePosition) : Vector2.zero, new Vector2(340, 300));
            window.ShowUtility();
        }

        private void OnDisable() => DestroyEditor();

        private void DestroyEditor()
        {
            if (editor != null) DestroyImmediate(editor);
            editor = null;
        }

        private void OnGUI()
        {
            if (target == null)
            {
                DestroyEditor();
                Close();
                GUIUtility.ExitGUI();
                return;
            }

            if (editor == null || editor.target != target)
            {
                DestroyEditor();
                editor = Editor.CreateEditor(target);
            }

            DrawHeader();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (editor != null) editor.OnInspectorGUI();
            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var icon = EditorGUIUtility.ObjectContent(target, target.GetType()).image;
                GUILayout.Label(icon, GUILayout.Width(18), GUILayout.Height(18));

                var owner = target.gameObject.name;
                GUILayout.Label(new GUIContent(ObjectNames.NicifyVariableName(target.GetType().Name) + "  (" + owner + ")",
                    owner), EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                if (TryGetEnabled(out bool enabled))
                {
                    EditorGUI.BeginChangeCheck();
                    bool next = EditorGUILayout.ToggleLeft("Enabled", enabled, GUILayout.Width(70));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(target, "Toggle Component");
                        SetEnabled(next);
                        EditorApplication.RepaintHierarchyWindow();
                    }
                }

                if (GUILayout.Button("\u2715", EditorStyles.toolbarButton, GUILayout.Width(24)))
                {
                    Close();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private bool TryGetEnabled(out bool value)
        {
            switch (target)
            {
                case Behaviour b: value = b.enabled; return true;
                case Renderer r: value = r.enabled; return true;
                case Collider c: value = c.enabled; return true;
                default: value = false; return false;
            }
        }

        private void SetEnabled(bool value)
        {
            switch (target)
            {
                case Behaviour b: b.enabled = value; break;
                case Renderer r: r.enabled = value; break;
                case Collider c: c.enabled = value; break;
            }
        }

        private void OnInspectorUpdate() => Repaint();
    }
}
