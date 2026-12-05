using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Floating mini Project window rooted at a folder: expandable tree, search, select/ping, open and drag assets.
    // Opened by Alt-clicking a Project tab. Esc / X closes; it also closes when it loses focus (except during a drag).
    public class FolderWindow : EditorWindow
    {
        private const float Width = 380f;
        private const float Height = 520f;
        private const float RowHeight = 20f;
        private const float Indent = 14f;

#if UNITY_EDITOR_WIN
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
#endif

        [SerializeField] private string rootFolder;

        private readonly HashSet<string> expanded = new HashSet<string>();
        private ScrollView list;
        private string search = string.Empty;
        private bool dragging;
        private bool escWasDown;

        public static void Open(string folderPath)
        {
            if (!AssetDatabase.IsValidFolder(folderPath)) return;
            var window = CreateInstance<FolderWindow>();
            window.rootFolder = folderPath;
            window.expanded.Add(folderPath);
            window.titleContent = new GUIContent(Path.GetFileName(folderPath));
            var size = new Vector2(Width, Height);
            window.position = new Rect(ComponentWindow.CenterOnEditor(size), size);
            window.ShowPopup();
            window.Build();
            window.Focus();
        }

        private void OnEnable()
        {
            if (!string.IsNullOrEmpty(rootFolder)) expanded.Add(rootFolder);
            Build();
        }

        private void OnLostFocus()
        {
            if (!dragging) Close();
        }

        private void Build()
        {
            var root = rootVisualElement;
            root.Clear();
            if (string.IsNullOrEmpty(rootFolder)) return;

            var frame = new VisualElement();
            frame.style.flexGrow = 1;
            frame.style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);
            frame.style.borderTopWidth = frame.style.borderBottomWidth = frame.style.borderLeftWidth = frame.style.borderRightWidth = 1;
            frame.style.borderTopColor = frame.style.borderBottomColor = frame.style.borderLeftColor = frame.style.borderRightColor = new Color(0.38f, 0.38f, 0.38f);
            root.Add(frame);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.height = 28;
            header.style.paddingLeft = 8;
            header.style.paddingRight = 6;
            var title = new Label(rootFolder) { tooltip = rootFolder };
            title.style.flexGrow = 1;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            var close = new Button(Close) { text = "\u2715", tooltip = "Close" };
            close.style.width = 22;
            close.style.height = 20;
            close.style.paddingLeft = 0;
            close.style.paddingRight = 0;
            header.Add(title);
            header.Add(close);
            frame.Add(header);

            var field = new TextField { value = search };
            field.style.marginLeft = 6;
            field.style.marginRight = 6;
            field.style.marginBottom = 4;
            field.RegisterValueChangedCallback(e =>
            {
                search = e.newValue;
                Refresh();
            });
            frame.Add(field);

            list = new ScrollView();
            list.style.flexGrow = 1;
            frame.Add(list);

            root.focusable = true;
            root.schedule.Execute(() => root.Focus());
            root.schedule.Execute(PollEscape).Every(30);
            Refresh();
        }

        private void Refresh()
        {
            if (list == null) return;
            list.Clear();

            if (!string.IsNullOrWhiteSpace(search))
            {
                foreach (var guid in AssetDatabase.FindAssets(search.Trim(), new[] { rootFolder }))
                    list.Add(MakeRow(AssetDatabase.GUIDToAssetPath(guid), 0, false));
                return;
            }

            AddChildren(rootFolder, 0);
        }

        private void AddChildren(string folder, int depth)
        {
            foreach (var sub in AssetDatabase.GetSubFolders(folder))
            {
                list.Add(MakeRow(sub, depth, true));
                if (expanded.Contains(sub)) AddChildren(sub, depth + 1);
            }

            foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                if (Path.GetDirectoryName(path).Replace('\\', '/') != folder) continue;
                list.Add(MakeRow(path, depth, true));
            }
        }

        private VisualElement MakeRow(string path, int depth, bool tree)
        {
            bool isFolder = AssetDatabase.IsValidFolder(path);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.height = RowHeight;
            row.style.flexShrink = 0;
            row.style.paddingLeft = 4 + depth * Indent;
            row.tooltip = path;

            var arrow = new Label(isFolder && tree ? (expanded.Contains(path) ? "\u25BE" : "\u25B8") : string.Empty);
            arrow.style.width = 12;
            arrow.style.unityTextAlign = TextAnchor.MiddleCenter;
            row.Add(arrow);

            var icon = new Image { image = AssetDatabase.GetCachedIcon(path) };
            icon.style.width = 16;
            icon.style.height = 16;
            icon.style.marginRight = 4;
            row.Add(icon);
            row.Add(new Label(Path.GetFileName(path)));

            bool pressed = false;
            row.RegisterCallback<PointerEnterEvent>(_ => row.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f));
            row.RegisterCallback<PointerLeaveEvent>(_ => row.style.backgroundColor = StyleKeyword.None);
            row.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                var obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null) return;
                pressed = true;

                if (isFolder && tree && e.clickCount == 1 && e.localPosition.x < 4 + depth * Indent + 14f)
                {
                    Toggle(path);
                    pressed = false;
                    return;
                }

                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
                if (e.clickCount >= 2)
                {
                    if (isFolder) Toggle(path);
                    else
                    {
                        AssetDatabase.OpenAsset(obj);
                        Close();
                    }
                    pressed = false;
                }
            });
            row.RegisterCallback<PointerUpEvent>(_ => pressed = false);
            row.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!pressed || (e.pressedButtons & 1) == 0) return;
                var obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null) return;
                pressed = false;
                dragging = true;
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.paths = new[] { path };
                DragAndDrop.objectReferences = new[] { obj };
                DragAndDrop.StartDrag(obj.name);
            });
            return row;
        }

        private void Toggle(string folder)
        {
            if (!expanded.Remove(folder)) expanded.Add(folder);
            Refresh();
        }

        private void PollEscape()
        {
#if UNITY_EDITOR_WIN
            bool down = (GetAsyncKeyState(0x1B) & 0x8000) != 0;
            bool pressed = down && !escWasDown;
            escWasDown = down;
            if (pressed && focusedWindow == this) Close();
#endif
        }
    }
}
