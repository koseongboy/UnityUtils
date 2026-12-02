using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    public class ComponentWindow : EditorWindow
    {
        [SerializeField] private Component target;

        private Editor editor;

        public static void Open(Component component, Vector2 screenPos)
        {
            if (component == null) return;

            var window = CreateInstance<ComponentWindow>();
            window.target = component;
            window.titleContent = new GUIContent(Title(component));
            window.ShowUtility();
            window.position = new Rect(screenPos, new Vector2(380f, 300f));
            window.Build();
        }

        private static string Title(Component c) => ObjectNames.GetInspectorTitle(c);

        private void OnEnable()
        {
            Build();
            EditorApplication.delayCall += CheckTarget;
        }

        private void OnDisable() => DestroyEditor();

        private void DestroyEditor()
        {
            if (editor != null) DestroyImmediate(editor);
            editor = null;
        }

        private void Build()
        {
            var root = rootVisualElement;
            root.Clear();
            DestroyEditor();

            if (target == null) return;

            titleContent = new GUIContent(Title(target));
            editor = Editor.CreateEditor(target);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.height = 22;
            header.style.paddingLeft = 4;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(0f, 0f, 0f, 0.35f);
            header.style.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 0.12f);

            var label = new Label();
            label.style.flexGrow = 1;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.text = Title(target) + "  (" + target.gameObject.name + ")";
            header.Add(label);

            var close = new Button(Close) { text = "x", tooltip = "Close" };
            close.style.width = 20;
            close.style.height = 18;
            close.style.paddingLeft = close.style.paddingRight = 0;
            header.Add(close);
            root.Add(header);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.paddingLeft = 4;
            scroll.contentContainer.style.paddingRight = 4;

            VisualElement body = null;
            try { body = editor.CreateInspectorGUI(); }
            catch (Exception e) { Debug.LogException(e); }

            if (body != null) scroll.Add(body);
            else scroll.Add(new IMGUIContainer(DrawIMGUI));
            root.Add(scroll);

            root.schedule.Execute(CheckTarget).Every(500);
        }

        private void DrawIMGUI()
        {
            if (editor == null || editor.target == null) return;
            EditorGUIUtility.labelWidth = Mathf.Max(80f, position.width * 0.4f);
            editor.OnInspectorGUI();
        }

        private void CheckTarget()
        {
            if (this != null && target == null) Close();
        }
    }
}
