using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Floating list of a folder's direct contents, opened by Alt-clicking a Project tab. Esc or focus loss closes it.
    public class FolderWindow : EditorWindow
    {
        private const float Width = 300f;
        private const float RowHeight = 20f;
        private const float MaxHeight = 480f;

        [SerializeField] private string folder;

        public static void Open(string folderPath, Vector2 screenPos)
        {
            if (!AssetDatabase.IsValidFolder(folderPath)) return;
            var window = CreateInstance<FolderWindow>();
            window.folder = folderPath;
            window.titleContent = new GUIContent(Path.GetFileName(folderPath));
            var count = window.Entries().Count;
            float height = Mathf.Clamp(count * RowHeight + 40f, 80f, MaxHeight);
            window.position = new Rect(screenPos, new Vector2(Width, height));
            window.ShowPopup();
            window.Build();
            window.Focus();
        }

        private void OnEnable() => Build();

        private void OnLostFocus() => Close();

        private List<string> Entries()
        {
            var list = new List<string>(AssetDatabase.GetSubFolders(folder));
            foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                if (Path.GetDirectoryName(path).Replace('\\', '/') == folder) list.Add(path);
            }
            return list;
        }

        private void Build()
        {
            var root = rootVisualElement;
            root.Clear();
            if (string.IsNullOrEmpty(folder)) return;

            var frame = new VisualElement();
            frame.style.flexGrow = 1;
            frame.style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);
            frame.style.borderTopWidth = frame.style.borderBottomWidth = frame.style.borderLeftWidth = frame.style.borderRightWidth = 1;
            var border = new Color(0.38f, 0.38f, 0.38f);
            frame.style.borderTopColor = frame.style.borderBottomColor = frame.style.borderLeftColor = frame.style.borderRightColor = border;
            root.Add(frame);

            var title = new Label(folder);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.paddingLeft = 8;
            title.style.height = 24;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            frame.Add(title);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            foreach (var path in Entries())
                scroll.Add(MakeRow(path));
            frame.Add(scroll);

            root.focusable = true;
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); Close(); } }, TrickleDown.TrickleDown);
            root.schedule.Execute(() => root.Focus());
        }

        private VisualElement MakeRow(string path)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.height = RowHeight;
            row.style.paddingLeft = 8;
            row.tooltip = path;

            var icon = new Image { image = AssetDatabase.GetCachedIcon(path) };
            icon.style.width = 16;
            icon.style.height = 16;
            icon.style.marginRight = 4;
            row.Add(icon);
            row.Add(new Label(Path.GetFileName(path)));

            row.RegisterCallback<PointerEnterEvent>(_ => row.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f));
            row.RegisterCallback<PointerLeaveEvent>(_ => row.style.backgroundColor = StyleKeyword.None);
            row.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                var obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null) return;
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
                if (e.clickCount >= 2 && !AssetDatabase.IsValidFolder(path))
                {
                    AssetDatabase.OpenAsset(obj);
                    Close();
                }
            });
            return row;
        }
    }
}
