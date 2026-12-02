using System;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    [Serializable]
    public class StyleEntry
    {
        public string key;
        public string iconId;
        public bool hasColor;
        public Color color = Color.white;

        public bool IsEmpty => string.IsNullOrEmpty(iconId) && !hasColor;
    }
}
