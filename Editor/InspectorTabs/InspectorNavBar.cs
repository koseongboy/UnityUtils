using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    public class InspectorNavBar : VisualElement
    {
        public const string ElementName = "UU_InspectorNavBar";

        private readonly Button back = MakeButton("<", "Back");
        private readonly Button forward = MakeButton(">", "Forward");
        private readonly VisualElement tabs = new VisualElement();

        public InspectorNavBar()
        {
            name = ElementName;
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0;
            style.height = 22;
            style.alignItems = Align.Center;
            style.paddingLeft = 2;
            style.paddingRight = 2;
            style.borderBottomWidth = 1;
            style.borderBottomColor = new Color(0f, 0f, 0f, 0.35f);
            style.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 0.08f);

            back.clicked += () => SelectionHistory.instance.Go(-1);
            forward.clicked += () => SelectionHistory.instance.Go(1);

            tabs.style.flexDirection = FlexDirection.Row;
            tabs.style.flexGrow = 1;
            tabs.style.justifyContent = Justify.FlexEnd;
            tabs.style.alignItems = Align.Center;
            tabs.style.overflow = Overflow.Hidden;

            Add(back);
            Add(forward);
            Add(tabs);

            RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            RegisterCallback<DragPerformEvent>(OnDragPerform);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                Selection.selectionChanged += Refresh;
                SelectionHistory.Changed += Refresh;
                BookmarkStore.Changed += Refresh;
                StyleData.Changed += Refresh;
                Refresh();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                Selection.selectionChanged -= Refresh;
                SelectionHistory.Changed -= Refresh;
                BookmarkStore.Changed -= Refresh;
                StyleData.Changed -= Refresh;
            });
        }

        private static Button MakeButton(string text, string tooltip)
        {
            var b = new Button { text = text, tooltip = tooltip };
            b.style.width = 22;
            b.style.height = 18;
            b.style.marginLeft = 1;
            b.style.marginRight = 1;
            b.style.paddingLeft = 0;
            b.style.paddingRight = 0;
            return b;
        }

        private void Refresh()
        {
            try
            {
                back.SetEnabled(SelectionHistory.instance.CanGoBack);
                forward.SetEnabled(SelectionHistory.instance.CanGoForward);
                RebuildTabs();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void RebuildTabs()
        {
            tabs.Clear();
            var ids = BookmarkStore.instance.Ids;
            for (int i = 0; i < ids.Count; i++)
                tabs.Add(MakeTab(i, BookmarkStore.Resolve(ids[i])));
        }

        private VisualElement MakeTab(int index, Object obj)
        {
            var tab = new VisualElement();
            tab.style.width = 22;
            tab.style.height = 18;
            tab.style.marginLeft = 1;
            tab.style.flexShrink = 0;
            tab.style.alignItems = Align.Center;
            tab.style.justifyContent = Justify.Center;
            tab.style.borderTopLeftRadius = tab.style.borderTopRightRadius =
                tab.style.borderBottomLeftRadius = tab.style.borderBottomRightRadius = 3;
            tab.tooltip = obj != null ? obj.name : "Missing (scene not loaded or object deleted)";

            if (obj != null && Selection.activeObject == obj)
                tab.style.backgroundColor = new Color(0.24f, 0.49f, 0.9f, 0.45f);

            var icon = new Image { scaleMode = ScaleMode.ScaleToFit };
            icon.style.width = 16;
            icon.style.height = 16;
            icon.pickingMode = PickingMode.Ignore;
            if (obj != null) icon.image = AssetPreview.GetMiniThumbnail(obj);
            else icon.tintColor = new Color(1f, 1f, 1f, 0.35f);
            if (obj != null && TryGetStyle(obj, out var styledIcon, out var tint))
            {
                if (styledIcon != null) icon.image = styledIcon;
                if (tint.HasValue) icon.tintColor = tint.Value;
            }
            if (icon.image == null) icon.image = EditorGUIUtility.IconContent("GameObject Icon").image;
            tab.Add(icon);

            tab.RegisterCallback<MouseDownEvent>(e =>
            {
                if (e.button == 0)
                {
                    if (obj == null) return;
                    if (e.altKey)
                    {
                        ComponentWindow.Open(obj, GUIUtility.GUIToScreenPoint(e.mousePosition));
                        e.StopPropagation();
                        return;
                    }
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
                else if (e.button == 1)
                {
                    var menu = new GenericMenu();
                    menu.AddItem(new GUIContent("Remove Bookmark"), false, () => BookmarkStore.instance.RemoveAt(index));
                    menu.ShowAsContext();
                }
                e.StopPropagation();
            });
            return tab;
        }

        // Mirrors the Hierarchy / Project styling so a bookmark looks like the original row.
        private static bool TryGetStyle(Object obj, out Texture icon, out Color? tint)
        {
            icon = null;
            tint = null;
            StyleEntry style;
            if (obj is GameObject go && !EditorUtility.IsPersistent(go))
            {
                if (!StyleData.instance.TryGet(StyleDomain.SceneObject, HierarchyStyler.GetKey(go), out style)) return false;
            }
            else
            {
                var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(obj));
                if (!StyleData.instance.TryGet(StyleDomain.Asset, guid, out style)) return false;
            }

            icon = IconRegistry.Get(style.iconId);
            if (style.hasColor) tint = style.color;
            return icon != null || tint.HasValue;
        }

        private static bool HasDroppable() =>
            DragAndDrop.objectReferences != null && DragAndDrop.objectReferences.Length > 0;

        private void OnDragUpdated(DragUpdatedEvent e)
        {
            if (!HasDroppable()) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Link;
            e.StopPropagation();
        }

        private void OnDragPerform(DragPerformEvent e)
        {
            if (!HasDroppable()) return;
            DragAndDrop.AcceptDrag();
            bool rejected = false;
            foreach (var obj in DragAndDrop.objectReferences)
                if (obj != null && !BookmarkStore.instance.Add(obj)) rejected = true;
            if (rejected)
                Debug.Log("UnityUtils: some objects were not bookmarked (already bookmarked, or scene object not saved yet).");
            e.StopPropagation();
        }
    }
}
