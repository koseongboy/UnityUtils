using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    // Not persisted to disk, but survives domain reloads.
    public class SelectionHistory : ScriptableSingleton<SelectionHistory>
    {
        private const int MaxEntries = 50;

        [SerializeField] private List<Object> entries = new List<Object>();
        [SerializeField] private int index = -1;

        private bool navigating;

        public static event Action Changed;

        public bool CanGoBack => FindValid(-1) >= 0;
        public bool CanGoForward => FindValid(1) >= 0;

        public void Record()
        {
            if (navigating) return;

            var current = Selection.activeObject;
            if (current == null) return;
            if (index >= 0 && index < entries.Count && entries[index] == current) return;

            if (index < entries.Count - 1) entries.RemoveRange(index + 1, entries.Count - index - 1);
            entries.Add(current);
            if (entries.Count > MaxEntries) entries.RemoveAt(0);
            index = entries.Count - 1;
            Changed?.Invoke();
        }

        public void Go(int direction)
        {
            var target = FindValid(direction);
            if (target < 0) return;

            index = target;
            navigating = true;
            try { Selection.activeObject = entries[index]; }
            finally { navigating = false; }
            Changed?.Invoke();
        }

        private int FindValid(int direction)
        {
            for (int i = index + direction; i >= 0 && i < entries.Count; i += direction)
                if (entries[i] != null) return i;
            return -1;
        }
    }
}
