using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Injects per-component header buttons and the paste button into Inspector windows.
    [InitializeOnLoad]
    public static class ComponentHeaderInjector
    {
        private const string ButtonName = "uu-header-buttons";
        private const string PasteName = "uu-paste-button";
        private const double Interval = 0.25;

        private static double nextTick;

        static ComponentHeaderInjector()
        {
            EditorApplication.update += Tick;
            Selection.selectionChanged += () => nextTick = 0;
            EditorApplication.delayCall += () => nextTick = 0;
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + Interval;

            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if (window == null || window.GetType().Name != "InspectorWindow") continue;
                try { Process(window.rootVisualElement); }
                catch (Exception) { }
            }
        }

        private static void Process(VisualElement root)
        {
            if (root == null) return;

            if (!UtilsSettings.IsEnabled(UtilsFeature.ComponentHeaderTools))
            {
                root.Query<VisualElement>(ButtonName).ForEach(e => e.RemoveFromHierarchy());
                root.Q(PasteName)?.RemoveFromHierarchy();
                return;
            }
            {
                root.userData = "uu-esc";
                root.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.Escape || !ComponentClipboard.HasAny) return;
                    ComponentClipboard.Clear();
                    nextTick = 0;
                    e.StopPropagation();
                }, TrickleDown.TrickleDown);
            }

            root.Query<VisualElement>().Build().ForEach(element =>
            {
                if (element.GetType().Name != "EditorElement") return;
                var component = GetTarget(element) as Component;
                if (component == null) return;
                Refresh(element, component);
            });

            RefreshPaste(root);
        }

        private static UnityEngine.Object GetTarget(VisualElement editorElement)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = editorElement.GetType();
            object editor = type.GetProperty("editor", flags)?.GetValue(editorElement)
                            ?? type.GetField("m_Editor", flags)?.GetValue(editorElement);
            return (editor as Editor)?.target;
        }

        private static void Refresh(VisualElement host, Component component)
        {
            var bar = host.Q<VisualElement>(ButtonName);
            if (bar == null)
            {
                bar = new VisualElement { name = ButtonName };
                bar.style.position = Position.Absolute;
                bar.style.top = 1;
                bar.style.right = 62;
                bar.style.flexDirection = FlexDirection.Row;
                host.Add(bar);
            }

            var copy = bar.Q<Button>("uu-copy");
            if (copy == null)
            {
                copy = CreateButton("uu-copy");
                copy.userData = component;
                copy.clicked += () => ComponentClipboard.Toggle((Component)copy.userData);
                bar.Add(copy);
            }
            copy.userData = component;
            var copied = ComponentClipboard.Contains(component);
            SetState(copy, copied, "TreeEditor.Duplicate", new Color(0.3f, 0.7f, 1f), "Toggle component for multi-copy");

            var save = bar.Q<Button>("uu-save");
            if (!EditorApplication.isPlaying)
            {
                if (save != null) bar.Remove(save);
                return;
            }
            if (save == null)
            {
                save = CreateButton("uu-save");
                save.clicked += () => PlayModeSaver.Save((Component)save.userData);
                bar.Add(save);
            }
            save.userData = component;
            SetState(save, PlayModeSaver.IsSaved(component), "SaveAs", new Color(0.3f, 0.85f, 0.3f), "Keep these values after exiting Play Mode");
        }

        // Flat icon button (no button chrome), tinted when active.
        private static Button CreateButton(string name)
        {
            var b = new Button { name = name };
            b.style.width = 20;
            b.style.height = 20;
            b.style.marginLeft = 1;
            b.style.marginRight = 1;
            b.style.marginTop = 0;
            b.style.marginBottom = 0;
            b.style.paddingLeft = b.style.paddingRight = b.style.paddingTop = b.style.paddingBottom = 0;
            b.style.backgroundColor = StyleKeyword.None;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
            b.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            b.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            b.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            b.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = new Color(1f, 1f, 1f, 0.1f));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = StyleKeyword.None);
            return b;
        }

        private static void SetState(Button b, bool on, string iconName, Color color, string tooltip)
        {
            b.text = string.Empty;
            b.tooltip = tooltip;
            var icon = EditorGUIUtility.FindTexture(iconName);
            if (icon != null) b.style.backgroundImage = Background.FromTexture2D(icon);
            b.style.unityBackgroundImageTintColor = on ? color : new Color(1f, 1f, 1f, 0.6f);
        }
        private static void RefreshPaste(VisualElement root)
        {
            var count = ComponentClipboard.PasteableCount(Selection.activeGameObject);
            var button = root.Q<Button>(PasteName);
            if (count == 0)
            {
                if (button != null) button.RemoveFromHierarchy();
                return;
            }

            if (button == null)
            {
                button = new Button { name = PasteName };
                button.style.marginTop = 4;
                button.style.marginLeft = 20;
                button.style.marginRight = 20;
                button.style.height = 24;
                button.clicked += () => ComponentClipboard.PasteInto(Selection.activeGameObject);
            }
            button.text = "Paste " + count + (count == 1 ? " component" : " components");

            if (button.parent == null)
            {
                var list = root.Q(className: "unity-inspector-editors-list");
                var parent = list?.parent ?? root;
                parent.Add(button);
            }
            else if (button.parent.IndexOf(button) != button.parent.childCount - 1) button.parent.Add(button);
        }
    }
}
