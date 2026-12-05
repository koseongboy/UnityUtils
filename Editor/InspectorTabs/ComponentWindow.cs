using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Borderless floating popup showing one component's inspector. Draggable by its header, closed with X / Esc.
    public class ComponentWindow : EditorWindow
    {
        private const float MaxHeight = 768f;
        private const float DefaultWidth = 420f;
        private const float HeaderHeight = 28f;

        [SerializeField] private Object target;

        private ScrollView scroll;
        private InspectorElement inspector;
#if UNITY_EDITOR_WIN
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
#endif

        // Window-independent mouse position; panel-local coordinates shift while the window moves and cause jitter.
        private Vector2 ScreenMouse(Vector2 local)
        {
#if UNITY_EDITOR_WIN
            if (GetCursorPos(out var p)) return new Vector2(p.x, p.y) / EditorGUIUtility.pixelsPerPoint;
#endif
            return position.position + local;
        }

        private Vector2 dragStartMouse;
        private Vector2 dragStartOrigin;
        private bool dragging;

        [SerializeField] private bool centered;

        public static void OpenCentered(Object obj)
        {
            if (obj == null) return;
            var size = new Vector2(InspectorWidth(), 120f);
            Open(obj, CenterOnEditor(size), true);
        }

        public static void Open(Object component, Vector2 screenPos) => Open(component, screenPos, false);

        private static void Open(Object component, Vector2 screenPos, bool center)
        {
            if (component == null) return;

            var window = CreateInstance<ComponentWindow>();
            window.centered = center;
            window.target = component;
            window.titleContent = new GUIContent(ObjectNames.GetInspectorTitle(component));
            window.position = new Rect(screenPos, new Vector2(InspectorWidth(), 120f));
            window.ShowPopup();
            window.Build();
            window.Focus();
        }

        private static float InspectorWidth()
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (w.GetType().Name == "InspectorWindow" && w.position.width > 100f) return w.position.width;
            return DefaultWidth;
        }

        private void OnEnable()
        {
            Build();
            EditorApplication.delayCall += CheckTarget;
        }

        private void Build()
        {
            var root = rootVisualElement;
            root.Clear();
            if (target == null) return;

            var frame = new VisualElement();
            frame.style.flexGrow = 1;
            frame.style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);
            SetBorder(frame, 1f, new Color(0.38f, 0.38f, 0.38f));
            SetRadius(frame, 4f);
            frame.style.overflow = Overflow.Hidden;
            root.Add(frame);

            frame.Add(BuildHeader());

            scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.paddingLeft = 4;
            scroll.contentContainer.style.paddingRight = 4;
            inspector = new InspectorElement(target);
            scroll.Add(inspector);
            if (target is GameObject go)
                foreach (var comp in go.GetComponents<Component>())
                    if (comp != null) scroll.Add(new InspectorElement(comp));
            frame.Add(scroll);

            root.focusable = true;
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); Close(); } }, TrickleDown.TrickleDown);
            root.schedule.Execute(PollEscape).Every(30);
            root.schedule.Execute(() => root.Focus());
            root.schedule.Execute(FitHeight).Every(100);
            root.schedule.Execute(CheckTarget).Every(500);
        }

        private VisualElement BuildHeader()
        {
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.height = HeaderHeight;
            header.style.flexShrink = 0;
            header.style.paddingLeft = 8;
            header.style.paddingRight = 6;

            var icon = new Image { image = EditorGUIUtility.ObjectContent(target, target.GetType()).image };
            icon.style.width = 16;
            icon.style.height = 16;
            icon.style.marginRight = 8;
            header.Add(icon);

            var label = new Label(            target is Component ? ObjectNames.NicifyVariableName(target.GetType().Name) : target.name);
                        label.tooltip = target is Component tc ? tc.gameObject.name : AssetDatabase.GetAssetPath(target);
            label.style.flexGrow = 1;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.fontSize = 13;
            header.Add(label);

            var close = new Button(Close) { text = "\u2715", tooltip = "Close" };
            close.style.width = 22;
            close.style.height = 20;
            close.style.paddingLeft = 0;
            close.style.paddingRight = 0;
            close.style.backgroundColor = StyleKeyword.None;
            SetBorder(close, 0f, Color.clear);
            close.RegisterCallback<PointerEnterEvent>(_ => close.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f));
            close.RegisterCallback<PointerLeaveEvent>(_ => close.style.backgroundColor = StyleKeyword.None);
            header.Add(close);

            header.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || e.target is Button) return;
                dragging = true;
                dragStartMouse = ScreenMouse(e.position);
                dragStartOrigin = position.position;
                header.CapturePointer(e.pointerId);
            });
            header.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!dragging) return;
                var mouse = ScreenMouse(e.position);
                var rect = position;
                rect.position = dragStartOrigin + (mouse - dragStartMouse);
                position = rect;
            });
            header.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!dragging) return;
                dragging = false;
                header.ReleasePointer(e.pointerId);
            });
            return header;
        }

        // Size the popup to its content, capped at MaxHeight.
        private void FitHeight()
        {
            if (scroll == null || inspector == null) return;
            float content = scroll.contentContainer.layout.height;
            if (float.IsNaN(content) || content <= 0f) return;

            float wanted = Mathf.Min(MaxHeight, content + HeaderHeight + 4f);
            if (Mathf.Abs(position.height - wanted) < 2f) return;
            var rect = position;
            rect.height = wanted;
            if (centered)
            {
                rect.y = CenterOnEditor(rect.size).y;
                centered = false;
            }
            position = rect;
        }

        // Screen-space top-left that centers a window of the given size over the main editor window.
        internal static Vector2 CenterOnEditor(Vector2 size)
        {
            var main = EditorGUIUtility.GetMainWindowPosition();
            return new Vector2(main.x + (main.width - size.x) * 0.5f, main.y + (main.height - size.y) * 0.5f);
        }

        private static void SetBorder(VisualElement e, float width, Color color)
        {
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = width;
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = color;
        }

        private static void SetRadius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }

        // Popup windows often never receive key events from the OS, so poll Esc while the pointer is over the popup.
        private bool escWasDown;

        private void PollEscape()
        {
#if UNITY_EDITOR_WIN
            bool down = (GetAsyncKeyState(0x1B) & 0x8000) != 0;
            bool pressed = down && !escWasDown;
            escWasDown = down;
            if (!pressed) return;
            var mouse = ScreenMouse(Vector2.zero);
            if (focusedWindow == this || new Rect(position.position, position.size).Contains(mouse)) Close();
#endif
        }

        private void CheckTarget()
        {
            if (this != null && target == null) Close();
        }
    }
}
