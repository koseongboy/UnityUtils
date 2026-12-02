using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    public enum UtilsFeature
    {
        HierarchyStyle,
        SceneSelector,
        ComponentMinimap,
        ProjectTabs,
        ProjectStyle,
        AutoFolderIcons,
        InspectorNavBar,
        ComponentHeaderTools,
        InspectorAttributes,
    }

    // Per-user feature toggles (EditorPrefs), so nothing is shared through version control.
    public static class UtilsSettings
    {
        private const string Prefix = "KoSeongBoy.UnityUtils.";

        public static string KeyOf(UtilsFeature feature)
        {
            switch (feature)
            {
                case UtilsFeature.ComponentMinimap: return Prefix + "ComponentMinimap";
                case UtilsFeature.AutoFolderIcons: return Prefix + "AutoFolderIcons";
                default: return Prefix + "Feature." + feature;
            }
        }

        public static bool IsEnabled(UtilsFeature feature) => EditorPrefs.GetBool(KeyOf(feature), true);

        public static void SetEnabled(UtilsFeature feature, bool value)
        {
            EditorPrefs.SetBool(KeyOf(feature), value);
            AutoFolderIcons.Invalidate();
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }

    public class UtilsSettingsWindow : EditorWindow
    {
        private struct Item
        {
            public UtilsFeature feature;
            public string label;
            public string tooltip;
        }

        private static readonly (string group, Item[] items)[] Groups =
        {
            ("Hierarchy", new[]
            {
                new Item { feature = UtilsFeature.HierarchyStyle, label = "Icon / color styling", tooltip = "Alt-click a hierarchy row's icon to pick an icon and color." },
                new Item { feature = UtilsFeature.SceneSelector, label = "Scene selector", tooltip = "Click a scene row to switch scenes." },
                new Item { feature = UtilsFeature.ComponentMinimap, label = "Component minimap", tooltip = "Component icons on each row. Alt-click opens a floating inspector." },
            }),
            ("Project", new[]
            {
                new Item { feature = UtilsFeature.ProjectTabs, label = "Folder tab bar", tooltip = "Tabs, back/forward and search bar over the Project window." },
                new Item { feature = UtilsFeature.ProjectStyle, label = "Icon / color styling", tooltip = "Alt-click an asset or folder to pick an icon and color." },
                new Item { feature = UtilsFeature.AutoFolderIcons, label = "Automatic folder icons", tooltip = "Icons chosen from the folder name (Scripts, Prefabs, ...)." },
            }),
            ("Inspector", new[]
            {
                new Item { feature = UtilsFeature.InspectorNavBar, label = "Navigation bar and Alt-click popup", tooltip = "Selection history bar and floating component windows." },
                new Item { feature = UtilsFeature.ComponentHeaderTools, label = "Component copy / Play Mode save buttons", tooltip = "Header icons and the multi-component Paste button." },
                new Item { feature = UtilsFeature.InspectorAttributes, label = "Custom [Header] foldouts and [ContextMenu] buttons", tooltip = "Replaces the default layout of your scripts' inspectors." },
            }),
        };

        [MenuItem("Tools/UnityUtils/Settings")]
        public static void Open()
        {
            var window = GetWindow<UtilsSettingsWindow>(true, "UnityUtils Settings");
            window.minSize = new Vector2(380f, 360f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox("These settings are stored per user on this machine and are not shared through version control.", MessageType.None);

            foreach (var (group, items) in Groups)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
                foreach (var item in items)
                {
                    bool current = UtilsSettings.IsEnabled(item.feature);
                    bool next = EditorGUILayout.ToggleLeft(new GUIContent(item.label, item.tooltip), current);
                    if (next != current) UtilsSettings.SetEnabled(item.feature, next);
                }
            }

            EditorGUILayout.Space(12);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Enable all")) SetAll(true);
                if (GUILayout.Button("Disable all")) SetAll(false);
            }
            EditorGUILayout.HelpBox("Inspector changes apply to already-open windows after the selection changes or the window is reopened.", MessageType.Info);
        }

        private static void SetAll(bool value)
        {
            foreach (UtilsFeature feature in System.Enum.GetValues(typeof(UtilsFeature)))
                UtilsSettings.SetEnabled(feature, value);
        }
    }
}
