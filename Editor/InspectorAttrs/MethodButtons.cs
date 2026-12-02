using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    // Builds buttons for [ContextMenu] methods; parameterized ones get an expandable argument form.
    public static class MethodButtons
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static |
                                           BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<MethodInfo, object[]> values = new Dictionary<MethodInfo, object[]>();
        private static readonly Dictionary<MethodInfo, bool> expanded = new Dictionary<MethodInfo, bool>();

        public static VisualElement Create(Object[] targets)
        {
            if (targets == null || targets.Length == 0 || targets[0] == null) return null;

            var methods = Collect(targets[0].GetType());
            if (methods.Count == 0) return null;

            var root = new VisualElement();
            root.style.marginTop = 6;
            foreach (var (method, label) in methods)
                root.Add(method.GetParameters().Length == 0
                    ? CreateSimple(method, label, targets)
                    : CreateWithParameters(method, label, targets));
            return root;
        }

        private static List<(MethodInfo, string)> Collect(Type type)
        {
            var chain = new List<Type>();
            for (var t = type; t != null && t != typeof(object); t = t.BaseType) chain.Add(t);
            chain.Reverse();

            var result = new List<(MethodInfo, string)>();
            var seen = new HashSet<string>();
            foreach (var t in chain)
            {
                foreach (var m in t.GetMethods(Flags))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters) continue;
                    var attr = m.GetCustomAttribute<ContextMenu>(false);
                    if (attr == null || attr.validate) continue;
                    if (!seen.Add(m.ToString())) continue;

                    var name = string.IsNullOrEmpty(attr.menuItem) ? m.Name : attr.menuItem;
                    var slash = name.LastIndexOf('/');
                    if (slash >= 0) name = name.Substring(slash + 1);
                    result.Add((m, name));
                }
            }
            return result;
        }

        private static string Signature(MethodInfo method)
        {
            var ps = method.GetParameters();
            var parts = new string[ps.Length];
            for (int i = 0; i < ps.Length; i++) parts[i] = TypeName(ps[i].ParameterType) + " " + ps[i].Name;
            return method.Name + "(" + string.Join(", ", parts) + ")";
        }

        private static string TypeName(Type t)
        {
            if (t == typeof(int)) return "int";
            if (t == typeof(float)) return "float";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(string)) return "string";
            if (t == typeof(long)) return "long";
            if (t == typeof(double)) return "double";
            return t.Name;
        }

        private static VisualElement CreateBox(MethodInfo method, string label)
        {
            var box = new VisualElement();
            box.style.marginTop = 4;
            box.style.marginBottom = 2;
            box.style.paddingLeft = 6;
            box.style.paddingRight = 6;
            box.style.paddingTop = 4;
            box.style.paddingBottom = 6;
            box.style.backgroundColor = new Color(0f, 0f, 0f, 0.15f);
            box.style.borderTopWidth = box.style.borderBottomWidth = box.style.borderLeftWidth = box.style.borderRightWidth = 1;
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderLeftColor = box.style.borderRightColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 3;

            var title = new Label("[ContextMenu] " + Signature(method));
            title.style.alignSelf = Align.FlexStart;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 4;
            box.Add(title);
            AttachCursorTip(box, label);
            return box;
        }

        // UITK tooltips anchor to the element rect; draw our own just below the cursor instead.
        // Topmost element under the panel tree; it carries the editor theme styles (the bare tree does not).
        private static VisualElement TopContainer(VisualElement e)
        {
            var tree = e.panel?.visualTree;
            if (tree == null) return null;
            while (e != null && e.parent != tree) e = e.parent;
            return e;
        }

        private static void AttachCursorTip(VisualElement owner, string text)
        {
            var tip = new Label(text) { pickingMode = PickingMode.Ignore };
            tip.style.position = Position.Absolute;
            tip.style.whiteSpace = WhiteSpace.NoWrap;
            tip.style.flexShrink = 0;
            tip.style.width = StyleKeyword.Auto;
            tip.style.minWidth = 24;
            tip.style.overflow = Overflow.Visible;
            tip.style.color = Color.white;
            tip.style.fontSize = 12;
            tip.style.unityTextAlign = TextAnchor.MiddleLeft;
            tip.style.paddingLeft = tip.style.paddingRight = 6;
            tip.style.paddingTop = tip.style.paddingBottom = 2;
            tip.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.95f);
            tip.style.borderTopWidth = tip.style.borderBottomWidth = tip.style.borderLeftWidth = tip.style.borderRightWidth = 1;
            tip.style.borderTopColor = tip.style.borderBottomColor = tip.style.borderLeftColor = tip.style.borderRightColor = new Color(0.4f, 0.4f, 0.4f);
            tip.style.borderTopLeftRadius = tip.style.borderTopRightRadius = tip.style.borderBottomLeftRadius = tip.style.borderBottomRightRadius = 3;

            // Parent the tip to the panel root so it draws above every field/button, but stays below popups.
            void Hide() => tip.RemoveFromHierarchy();

            owner.RegisterCallback<PointerMoveEvent>(e =>
            {
                var root = TopContainer(owner);
                if (root == null) return;
                if (tip.parent != root) root.Add(tip);
                var local = root.WorldToLocal(e.position);
                tip.style.left = local.x + 10;
                tip.style.top = local.y + 18;
                tip.BringToFront();
            });
            owner.RegisterCallback<PointerLeaveEvent>(_ => Hide());
            owner.RegisterCallback<DetachFromPanelEvent>(_ => Hide());
        }

        private static VisualElement CreateSimple(MethodInfo method, string label, Object[] targets)
        {
            var box = CreateBox(method, label);
            box.Add(new Button(() => Invoke(method, targets, Array.Empty<object>())) { text = "Start" });
            return box;
        }

        private static VisualElement CreateWithParameters(MethodInfo method, string label, Object[] targets)
        {
            var parameters = method.GetParameters();
            if (!values.TryGetValue(method, out var args) || args.Length != parameters.Length)
            {
                args = new object[parameters.Length];
                for (int i = 0; i < args.Length; i++) args[i] = DefaultFor(parameters[i]);
                values[method] = args;
            }

            var box = CreateBox(method, label);

            bool supported = true;
            for (int i = 0; i < parameters.Length; i++)
            {
                int index = i;
                var field = CreateField(parameters[i], args[i], v => args[index] = v);
                if (field == null)
                {
                    supported = false;
                    box.Add(new Label($"{ObjectNames.NicifyVariableName(parameters[i].Name)}: unsupported type {parameters[i].ParameterType.Name}"));
                }
                else box.Add(field);
            }

            var start = new Button(() => Invoke(method, targets, (object[])args.Clone())) { text = "Start" };
            start.style.marginTop = 4;
            start.SetEnabled(supported);
            box.Add(start);
            return box;
        }
        private static object DefaultFor(ParameterInfo p)
        {
            var type = p.ParameterType;
            if (p.HasDefaultValue && p.DefaultValue != null && !(p.DefaultValue is DBNull) && !(p.DefaultValue is Missing))
            {
                try { return type.IsEnum ? Enum.ToObject(type, p.DefaultValue) : Convert.ChangeType(p.DefaultValue, type); }
                catch (Exception) { }
            }
            if (type == typeof(string)) return string.Empty;
            if (type == typeof(Color)) return Color.white;
            if (type.IsValueType) return Activator.CreateInstance(type);
            return null;
        }

        private static VisualElement CreateField(ParameterInfo p, object current, Action<object> set)
        {
            var type = p.ParameterType;
            var label = ObjectNames.NicifyVariableName(p.Name);

            if (type == typeof(int))
            {
                var f = new IntegerField(label) { value = (int)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(long))
            {
                var f = new LongField(label) { value = (long)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(float))
            {
                var f = new FloatField(label) { value = (float)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(double))
            {
                var f = new DoubleField(label) { value = (double)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(bool))
            {
                var f = new Toggle(label) { value = (bool)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(string))
            {
                var f = new TextField(label) { value = (string)current ?? string.Empty };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type.IsEnum)
            {
                var value = (Enum)Enum.ToObject(type, current ?? Activator.CreateInstance(type));
                if (type.IsDefined(typeof(FlagsAttribute), false))
                {
                    var f = new EnumFlagsField(label, value);
                    f.RegisterValueChangedCallback(e => set(e.newValue));
                    return f;
                }
                var en = new EnumField(label, value);
                en.RegisterValueChangedCallback(e => set(e.newValue));
                return en;
            }
            if (type == typeof(Vector2))
            {
                var f = new Vector2Field(label) { value = (Vector2)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(Vector3))
            {
                var f = new Vector3Field(label) { value = (Vector3)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(Vector4))
            {
                var f = new Vector4Field(label) { value = (Vector4)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(Color))
            {
                var f = new ColorField(label) { value = (Color)current };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            if (type == typeof(LayerMask))
            {
                var f = new LayerMaskField(label, ((LayerMask)current).value);
                f.RegisterValueChangedCallback(e => set((LayerMask)e.newValue));
                return f;
            }
            if (typeof(Object).IsAssignableFrom(type))
            {
                var f = new ObjectField(label)
                {
                    objectType = type,
                    allowSceneObjects = true,
                    value = current as Object,
                };
                f.RegisterValueChangedCallback(e => set(e.newValue));
                return f;
            }
            return null;
        }

        private static void Invoke(MethodInfo method, Object[] targets, object[] args)
        {
            try
            {
                if (method.IsStatic)
                {
                    Run(method, null, args);
                    return;
                }

                foreach (var t in targets)
                {
                    if (t == null) continue;
                    if (!Application.isPlaying) Undo.RecordObject(t, method.Name);
                    Run(method, t, (object[])args.Clone());
                    EditorUtility.SetDirty(t);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private static void Run(MethodInfo method, object instance, object[] args)
        {
            try
            {
                var result = method.Invoke(instance, args);
                if (result is IEnumerator routine && instance is MonoBehaviour mb && Application.isPlaying)
                    mb.StartCoroutine(routine);
            }
            catch (TargetInvocationException ex)
            {
                Debug.LogException(ex.InnerException ?? ex);
            }
        }
    }
}
