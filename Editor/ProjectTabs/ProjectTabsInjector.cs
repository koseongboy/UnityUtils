using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Keeps a ProjectTabBar present in every Project Browser window, across domain reloads and window re-creation.
    [InitializeOnLoad]
    public static class ProjectTabsInjector
    {
        private const double Interval = 0.5;
        private static double nextCheck;

        static ProjectTabsInjector()
        {
            EditorApplication.update += OnUpdate;
            EditorApplication.delayCall += Inject;
        }

        private static void OnUpdate()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + Interval;
            Inject();
        }

        private static void Inject()
        {
            if (!ProjectBrowserAccess.IsAvailable) return;
            bool enabled = UtilsSettings.IsEnabled(UtilsFeature.ProjectTabs);

            foreach (var obj in ProjectBrowserAccess.FindWindows())
            {
                if (!(obj is EditorWindow window)) continue;

                VisualElement root;
                try { root = window.rootVisualElement; }
                catch (System.Exception) { continue; }
                if (root == null) continue;

                var existing = root.Q<ProjectTabBar>(ProjectTabBar.ElementName);
                if (!enabled)
                {
                    existing?.RemoveFromHierarchy();
                    continue;
                }
                if (existing != null)
                {
                    if (root.IndexOf(existing) != 0) existing.SendToBack();
                    continue;
                }

                root.Insert(0, new ProjectTabBar(window));
            }
        }
    }
}
