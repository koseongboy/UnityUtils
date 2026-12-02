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
                new Item { feature = UtilsFeature.HierarchyStyle, label = "Icon / color styling", tooltip = "Lets you give hierarchy rows a custom icon and color.\nHow to use: Alt-click a row in the Hierarchy and pick an icon/color from the palette." },
                new Item { feature = UtilsFeature.SceneSelector, label = "Scene selector", tooltip = "Turns scene rows into a scene switcher with favorites.\nHow to use: click the scene name row in the Hierarchy to open the scene list; hover an entry to see its path." },
                new Item { feature = UtilsFeature.ComponentMinimap, label = "Component minimap", tooltip = "Shows each object's component icons on its Hierarchy row.\nHow to use: hover an icon for the name, click to select, Alt-click to open that component in a floating window." },
            }),
            ("Project", new[]
            {
                new Item { feature = UtilsFeature.ProjectTabs, label = "Folder tab bar", tooltip = "Adds a bar over the Project window with back/forward, folder tabs and search.\nHow to use: drag a folder onto the bar to add a tab, click a tab to jump to it, use the arrows to go back/forward." },
                new Item { feature = UtilsFeature.ProjectStyle, label = "Icon / color styling", tooltip = "Lets you give assets and folders a custom icon and color.\nHow to use: Alt-click an item in the Project window and pick an icon/color from the palette." },
                new Item { feature = UtilsFeature.AutoFolderIcons, label = "Automatic folder icons", tooltip = "Automatically picks folder icons from the folder name or contents (Scripts, Prefabs, ...).\nTurn this off if folders show icons you did not set yourself." },
            }),
            ("Inspector", new[]
            {
                new Item { feature = UtilsFeature.InspectorNavBar, label = "Navigation bar and Alt-click popup", tooltip = "Adds a bar at the top of the Inspector with back/forward selection history and bookmarks.\nHow to use: use the arrows to revisit previous selections, bookmark the current object, Alt-click a component header to pop it out." },
                new Item { feature = UtilsFeature.ComponentHeaderTools, label = "Component copy / Play Mode save buttons", tooltip = "Adds icon buttons to each component header.\nHow to use: Copy icon marks components for multi-copy (Esc cancels), Paste pastes them on another object; Save icon keeps Play Mode changes after you stop." },
                new Item { feature = UtilsFeature.InspectorAttributes, label = "Custom [Header] foldouts and [ContextMenu] buttons", tooltip = "Replaces the default inspector of your scripts with foldouts for [Header] groups and buttons for [ContextMenu] methods.\nHow to use: add [Header] / [ContextMenu] attributes to your scripts; click a method box's Start button to run it." },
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
