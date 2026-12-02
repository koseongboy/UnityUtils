using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Keeps a navigation bar and the component-header hook alive in every Inspector window.
    [InitializeOnLoad]
    public static class InspectorInjector
    {
        private const double IntervalSeconds = 0.5;

        private static readonly Type InspectorType = Type.GetType("UnityEditor.InspectorWindow, UnityEditor");
        private static double nextCheck;

        static InspectorInjector()
        {
            Selection.selectionChanged += SelectionHistory.instance.Record;
            EditorApplication.update += Update;
        }

        private static void Update()
        {
            if (InspectorType == null || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + IntervalSeconds;

            try
            {
                foreach (var obj in Resources.FindObjectsOfTypeAll(InspectorType))
                    if (obj is EditorWindow window) Inject(window);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static void Inject(EditorWindow window)
        {
            var root = window.rootVisualElement;
            if (root == null) return;
            var existing = root.Q(InspectorNavBar.ElementName);
            if (!UtilsSettings.IsEnabled(UtilsFeature.InspectorNavBar))
            {
                existing?.RemoveFromHierarchy();
                return;
            }
            if (existing != null) return;

            var bar = new InspectorNavBar();
            root.Insert(0, bar);
            ComponentHeaderHook.Attach(window, root, bar);
        }
    }
}
