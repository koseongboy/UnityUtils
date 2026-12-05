using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoSeongBoy.UnityUtils
{
    // Alt-click or Alt-drag on a component header opens that component in its own window.
    // The inspector tree is internal, so headers are found by element name and matched to editors defensively.
    public class ComponentHeaderHook
    {
        private readonly EditorWindow window;
        private readonly VisualElement root;

        private UnityEngine.Object pending;

        private ComponentHeaderHook(EditorWindow window, VisualElement root)
        {
            this.window = window;
            this.root = root;
        }

        public static void Attach(EditorWindow window, VisualElement root, VisualElement owner)
        {
            var hook = new ComponentHeaderHook(window, root);
            root.RegisterCallback<MouseDownEvent>(hook.OnMouseDown, TrickleDown.TrickleDown);
            root.RegisterCallback<MouseUpEvent>(hook.OnMouseUp, TrickleDown.TrickleDown);
            owner.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                root.UnregisterCallback<MouseDownEvent>(hook.OnMouseDown, TrickleDown.TrickleDown);
                root.UnregisterCallback<MouseUpEvent>(hook.OnMouseUp, TrickleDown.TrickleDown);
            });
        }

        private void OnMouseDown(MouseDownEvent e)
        {
            pending = null;
            if (e.button != 0 || !e.altKey) return;

            try
            {
                var component = FindTarget(e.target as VisualElement);
                if (component == null) return;

                pending = component;
                root.CaptureMouse();
                e.StopImmediatePropagation();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private void OnMouseUp(MouseUpEvent e)
        {
            if (pending == null) return;

            var component = pending;
            pending = null;
            if (root.HasMouseCapture()) root.ReleaseMouse();
            e.StopImmediatePropagation();

            try
            {
                if (component is Component)
                {
                    var pos = window.position.position + root.LocalToWorld(e.mousePosition);
                    ComponentWindow.Open(component, pos);
                }
                else
                {
                    ComponentWindow.OpenCentered(component);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        // Components match by header name; the object's own header (GameObject / ScriptableObject / asset) falls back to position.
        private UnityEngine.Object FindTarget(VisualElement target)
        {
            var header = FindHeaderAncestor(target);
            if (header == null) return null;

            var editors = GetEditors();
            if (editors == null || editors.Length == 0) return null;

            var headers = new List<VisualElement>();
            CollectHeaders(root, headers);

            var byName = Normalize(header.name);
            if (byName.Length > 0)
            {
                foreach (var editor in editors)
                {
                    if (editor == null || !(editor.target is Component c)) continue;
                    if (byName.Contains(Normalize(c.GetType().Name))) return c;
                }
            }

            int index = headers.IndexOf(header);
            if (index >= 0 && headers.Count == editors.Length && editors[index] != null && editors[index].target is Component byIndex)
                return byIndex;
            // The top header belongs to the inspected object; editors[0] may be an importer, so prefer the selection.
            if (index == 0) return InspectedObject(editors);
            return null;
        }

        private UnityEngine.Object InspectedObject(Editor[] editors)
        {
            bool locked = false;
            try
            {
                var prop = window.GetType().GetProperty("isLocked", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                locked = prop != null && (bool)prop.GetValue(window);
            }
            catch (Exception)
            {
            }

            if (!locked && Selection.activeObject != null) return Selection.activeObject;
            foreach (var editor in editors)
                if (editor != null && editor.target != null && !(editor.target is Component) && !(editor.target is AssetImporter))
                    return editor.target;
            return null;
        }

        private VisualElement FindHeaderAncestor(VisualElement target)
        {
            VisualElement found = null;
            for (var ve = target; ve != null && ve != root; ve = ve.parent)
                if (IsHeader(ve)) found = ve;
            return found;
        }

        private static bool IsHeader(VisualElement ve) =>
            !string.IsNullOrEmpty(ve.name) && ve.name.EndsWith("Header", StringComparison.OrdinalIgnoreCase);

        private static void CollectHeaders(VisualElement ve, List<VisualElement> result)
        {
            foreach (var child in ve.Children())
            {
                if (IsHeader(child)) result.Add(child);
                else CollectHeaders(child, result);
            }
        }

        private static string Normalize(string s) =>
            string.IsNullOrEmpty(s) ? "" : s.Replace(" ", "").Replace("(Script)", "").ToLowerInvariant();

        private Editor[] GetEditors()
        {
            try
            {
                var prop = window.GetType().GetProperty("tracker", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop?.GetValue(window) is ActiveEditorTracker tracker) return tracker.activeEditors;
            }
            catch (Exception)
            {
            }
            return ActiveEditorTracker.sharedTracker.activeEditors;
        }
    }
}
