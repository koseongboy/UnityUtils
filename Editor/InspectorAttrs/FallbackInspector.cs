using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    // Lowest-priority editor: only handles user scripts and defers to any more specific editor.
    [CanEditMultipleObjects]
    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true)]
    public class FallbackInspector : Editor
    {
        private const string HeaderLabelClass = "unity-header-drawer__label";

        public override VisualElement CreateInspectorGUI()
        {
            if (!IsUserScript(target) || !UtilsSettings.IsEnabled(UtilsFeature.InspectorAttributes)) return null;

            var root = new VisualElement();
            var type = target.GetType();

            VisualElement container = root;

            var prop = serializedObject.GetIterator();
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (prop.propertyPath == "m_Script")
                {
                    var script = new PropertyField(prop);
                    script.SetEnabled(false);
                    root.Add(script);
                    continue;
                }

                var header = FindHeader(type, prop.name);
                if (header != null)
                {
                    var foldout = CreateFoldout(type, header);
                    root.Add(foldout);
                    container = foldout;
                }

                var field = new PropertyField(prop);
                if (header != null) HideHeaderLabel(field);
                container.Add(field);
            }

            var buttons = MethodButtons.Create(targets);
            if (buttons != null) root.Add(buttons);
            return root;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }

        private static bool IsUserScript(Object obj)
        {
            if (obj == null) return false;
            MonoScript script = null;
            if (obj is MonoBehaviour mb) script = MonoScript.FromMonoBehaviour(mb);
            else if (obj is ScriptableObject so) script = MonoScript.FromScriptableObject(so);
            if (script == null) return false;

            var path = AssetDatabase.GetAssetPath(script);
            if (path.StartsWith("Assets/", StringComparison.Ordinal)) return true;
            return path.StartsWith("Packages/", StringComparison.Ordinal)
                   && !path.StartsWith("Packages/com.unity.", StringComparison.Ordinal);
        }

        private static string FindHeader(Type type, string fieldName)
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
            {
                var field = t.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                var attr = field.GetCustomAttribute<HeaderAttribute>(true);
                return attr?.header;
            }
            return null;
        }

        private static Foldout CreateFoldout(Type type, string header)
        {
            var key = $"KoSeongBoy.UnityUtils.Header.{type.FullName}.{header}";
            var foldout = new Foldout { text = header, value = EditorPrefs.GetBool(key, true) };
            foldout.style.marginTop = 4;
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == foldout) EditorPrefs.SetBool(key, evt.newValue);
            });
            return foldout;
        }

        private static void HideHeaderLabel(PropertyField field)
        {
            void Hide(GeometryChangedEvent evt)
            {
                var label = field.Q<Label>(className: HeaderLabelClass);
                if (label == null) return;
                label.style.display = DisplayStyle.None;
                field.UnregisterCallback<GeometryChangedEvent>(Hide);
            }
            field.RegisterCallback<GeometryChangedEvent>(Hide);
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(ScriptableObject), true, isFallback = true)]
    public class ScriptableObjectFallbackInspector : FallbackInspector { }
}
