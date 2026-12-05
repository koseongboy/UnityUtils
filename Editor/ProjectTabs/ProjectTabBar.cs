using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Back/Forward + bookmarked folder tabs, injected under a Project Browser's tab header.
    public class ProjectTabBar : VisualElement
    {
        public const string ElementName = "UnityUtilsProjectTabBar";
        private const int MaxHistory = 100;

        private readonly EditorWindow window;
        private readonly Button back;
        private readonly Button forward;
        private readonly VisualElement tabs;

        private readonly List<string> history = new List<string>();
        private int index = -1;
        private string lastSeen;

        public ProjectTabBar(EditorWindow window)
        {
            this.window = window;
            name = ElementName;

            style.position = Position.Absolute;
            style.top = 0;
            style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(0.22f, 0.22f, 0.22f) : new Color(0.8f, 0.8f, 0.8f);
            // Leave the native "+" (create) button visible at the far left.
            style.left = 28;
            style.right = 0;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = 22;
            style.paddingLeft = 2;
            style.paddingRight = 2;
            back = MakeNavButton("<", () => Step(-1));
            forward = MakeNavButton(">", () => Step(1));
            Add(back);
            Add(forward);

            tabs = new VisualElement();
            tabs.style.flexDirection = FlexDirection.Row;
            tabs.style.flexGrow = 1;
            tabs.style.flexShrink = 1;
            tabs.style.overflow = Overflow.Hidden;
            tabs.style.marginLeft = 4;
            Add(tabs);

            var search = new TextField { value = "" };
            search.style.width = 140;
            search.style.flexShrink = 0;
            search.style.marginLeft = 2;
            search.style.marginRight = 2;
            search.RegisterValueChangedCallback(e => ProjectBrowserAccess.SetSearch(window, e.newValue));
            Add(search);

            RegisterCallback<DragEnterEvent>(OnDragEnter);
            RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            RegisterCallback<DragPerformEvent>(OnDragPerform);
            RegisterCallback<AttachToPanelEvent>(_ => ProjectTabsData.Changed += Rebuild);
            RegisterCallback<DetachFromPanelEvent>(_ => ProjectTabsData.Changed -= Rebuild);

            schedule.Execute(Poll).Every(150);
            Rebuild();
            UpdateButtons();
        }

        private Button MakeNavButton(string text, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.style.width = 20;
            b.style.height = 18;
            b.style.marginLeft = 1;
            b.style.marginRight = 1;
            b.style.paddingLeft = 0;
            b.style.paddingRight = 0;
            b.style.fontSize = 9;
            return b;
        }

        private void Poll()
        {
            if (window == null) return;
            var folder = ProjectBrowserAccess.GetCurrentFolder(window);
            if (folder == null || folder == lastSeen) return;
            lastSeen = folder;

            if (index >= 0 && index < history.Count && history[index] == folder) return;

            if (index < history.Count - 1) history.RemoveRange(index + 1, history.Count - index - 1);
            history.Add(folder);
            if (history.Count > MaxHistory) history.RemoveAt(0);
            index = history.Count - 1;
            UpdateButtons();
            RefreshActive();
        }

        private void Step(int delta)
        {
            int target = index + delta;
            while (target >= 0 && target < history.Count && !AssetDatabase.IsValidFolder(history[target]))
            {
                history.RemoveAt(target);
                if (delta < 0) { target--; index--; }
            }

            if (target < 0 || target >= history.Count)
            {
                UpdateButtons();
                return;
            }

            index = target;
            lastSeen = history[index];
            ProjectBrowserAccess.Navigate(window, history[index]);
            UpdateButtons();
            RefreshActive();
        }

        private void UpdateButtons()
        {
            back.SetEnabled(index > 0);
            forward.SetEnabled(index >= 0 && index < history.Count - 1);
        }

        private void Rebuild()
        {
            tabs.Clear();
            var data = ProjectTabsData.instance;
            foreach (var guid in data.Guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path)) continue;
                tabs.Add(MakeTab(guid, path));
            }
            RefreshActive();
        }

        private VisualElement MakeTab(string guid, string path)
        {
            var tab = new VisualElement { name = path, tooltip = path };
            tab.style.flexDirection = FlexDirection.Row;
            tab.style.alignItems = Align.Center;
            tab.style.flexShrink = 0;
            tab.style.height = 18;
            tab.style.paddingLeft = 4;
            tab.style.paddingRight = 6;
            tab.style.marginRight = 2;
            tab.style.borderTopLeftRadius = 3;
            tab.style.borderTopRightRadius = 3;
            tab.style.borderBottomLeftRadius = 3;
            tab.style.borderBottomRightRadius = 3;

            var icon = new Image { image = IconRegistry.Get("Folder") };
            icon.style.width = 14;
            icon.style.height = 14;
            icon.style.marginRight = 3;
            tab.Add(icon);
            tab.Add(new Label(System.IO.Path.GetFileName(path)));

            tab.RegisterCallback<PointerEnterEvent>(_ => SetHover(tab, true));
            tab.RegisterCallback<PointerLeaveEvent>(_ => SetHover(tab, false));
            tab.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                var current = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(current)) return;
                if (e.altKey)
                {
                    FolderWindow.Open(current, GUIUtility.GUIToScreenPoint(e.position));
                    e.StopPropagation();
                    return;
                }
                lastSeen = null;
                ProjectBrowserAccess.Navigate(window, current);
                e.StopPropagation();
            });
            tab.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                evt.menu.AppendAction("Remove Tab", _ => ProjectTabsData.instance.Remove(guid));
            }));

            tab.userData = path;
            return tab;
        }

        private void SetHover(VisualElement tab, bool hover)
        {
            if (tab.userData as string == lastSeen) return;
            tab.style.backgroundColor = hover ? new Color(1f, 1f, 1f, 0.12f) : StyleKeyword.None;
        }

        private void RefreshActive()
        {
            foreach (var tab in tabs.Children())
            {
                bool active = tab.userData as string == lastSeen;
                tab.style.backgroundColor = active ? new Color(0.24f, 0.49f, 0.9f, 0.45f) : StyleKeyword.None;
            }
        }

        private static string DraggedFolder()
        {
            foreach (var path in DragAndDrop.paths)
                if (AssetDatabase.IsValidFolder(path)) return path;
            return null;
        }

        private void OnDragEnter(DragEnterEvent e) => OnDragUpdated(null);

        private void OnDragUpdated(DragUpdatedEvent e)
        {
            if (DraggedFolder() != null) DragAndDrop.visualMode = DragAndDropVisualMode.Link;
        }

        private void OnDragUpdated(object _) => OnDragUpdated((DragUpdatedEvent)null);

        private void OnDragPerform(DragPerformEvent e)
        {
            var folder = DraggedFolder();
            if (folder == null) return;
            DragAndDrop.AcceptDrag();
            ProjectTabsData.instance.Add(AssetDatabase.AssetPathToGUID(folder));
            e.StopPropagation();
        }
    }
}

