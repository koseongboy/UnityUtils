using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Color + icon picker shown on Alt-click. Shared by hierarchy and project styling.
    public class PalettePopup : PopupWindowContent
    {
        private static readonly Color[] Colors =
        {
            new Color(0.30f, 0.30f, 0.30f),
            new Color(0.90f, 0.30f, 0.30f),
            new Color(0.95f, 0.65f, 0.25f),
            new Color(0.75f, 0.85f, 0.30f),
            new Color(0.30f, 0.80f, 0.40f),
            new Color(0.30f, 0.80f, 0.75f),
            new Color(0.35f, 0.60f, 1.00f),
            new Color(0.65f, 0.45f, 0.95f),
            new Color(0.95f, 0.40f, 0.70f),
        };

        private const float Cell = 28f;
        private const float Pad = 8f;
        private const int Columns = 10;

        private readonly StyleEntry current;
        private readonly Action<Color?> onColor;
        private readonly Action<string> onIcon;
        private readonly List<string> icons = new List<string>();

        // onColor(null) clears the color, onIcon(null) clears the icon.
        public PalettePopup(StyleEntry current, Action<Color?> onColor, Action<string> onIcon)
        {
            this.current = current;
            this.onColor = onColor;
            this.onIcon = onIcon;

            foreach (var id in IconRegistry.Ids)
                if (IconRegistry.Get(id) != null) icons.Add(id);
        }

        public override Vector2 GetWindowSize()
        {
            int iconRows = Mathf.CeilToInt((icons.Count + 1) / (float)Columns);
            int letterRows = Mathf.CeilToInt(LetterIcon.Characters.Length / (float)Columns);
            return new Vector2(Columns * Cell + Pad * 2, Cell + (iconRows + letterRows) * Cell + Pad * 4);
        }

        public override void OnGUI(Rect rect)
        {
            float y = Pad;

            if (Button(CellRect(0, y), false, "✕"))
                Choose(() => onColor(null));
            for (int i = 0; i < Colors.Length; i++)
            {
                var c = Colors[i];
                var r = CellRect(i + 1, y);
                bool selected = current != null && current.hasColor && current.color == c;
                if (Button(r, selected, null))
                    Choose(() => onColor(c));
                EditorGUI.DrawRect(Inset(r), c);
            }

            y += Cell + Pad;

            if (Button(CellRect(0, y), false, "✕"))
                Choose(() => onIcon(null));
            for (int i = 0; i < icons.Count; i++)
            {
                var id = icons[i];
                var r = CellRect(i + 1, y);
                bool selected = current != null && current.iconId == id;
                if (Button(r, selected, null))
                    Choose(() => onIcon(id));
                GUI.DrawTexture(Inset(r), IconRegistry.Get(id), ScaleMode.ScaleToFit);
            }

            y += Mathf.CeilToInt((icons.Count + 1) / (float)Columns) * Cell + Pad;

            for (int i = 0; i < LetterIcon.Characters.Length; i++)
            {
                var id = LetterIcon.Prefix + LetterIcon.Characters[i];
                var r = CellRect(i, y);
                bool selected = current != null && current.iconId == id;
                if (Button(r, selected, null))
                    Choose(() => onIcon(id));
                GUI.DrawTexture(Inset(r), IconRegistry.Get(id), ScaleMode.ScaleToFit);
            }
        }

        private void Choose(Action action)
        {
            action();
            editorWindow.Close();
        }

        private static Rect CellRect(int index, float y) =>
            new Rect(Pad + (index % Columns) * Cell, y + (index / Columns) * Cell, Cell, Cell);

        private static Rect Inset(Rect r) => new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10);

        private static bool Button(Rect r, bool selected, string label)
        {
            var e = Event.current;
            bool hover = r.Contains(e.mousePosition);

            if (e.type == EventType.Repaint)
            {
                if (selected) EditorGUI.DrawRect(r, new Color(0.24f, 0.45f, 0.70f, 0.8f));
                else if (hover) EditorGUI.DrawRect(r, new Color(1f, 1f, 1f, 0.12f));
            }

            if (label != null)
                GUI.Label(r, label, new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter });

            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                e.Use();
                return true;
            }
            return false;
        }
    }
}
