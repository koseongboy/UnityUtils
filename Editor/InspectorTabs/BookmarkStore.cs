using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KoSeongBoy.UnityUtils
{
    // Per-user bookmarks. Stored in UserSettings so they are not shared through version control.
    [FilePath("UserSettings/UnityUtilsBookmarks.asset", FilePathAttribute.Location.ProjectFolder)]
    public class BookmarkStore : ScriptableSingleton<BookmarkStore>
    {
        [SerializeField] private List<string> ids = new List<string>();

        public static event Action Changed;

        public IReadOnlyList<string> Ids => ids;

        public bool Add(Object obj)
        {
            var id = ToId(obj);
            if (id == null || ids.Contains(id)) return false;
            ids.Add(id);
            Commit();
            return true;
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= ids.Count) return;
            ids.RemoveAt(index);
            Commit();
        }

        public static Object Resolve(string id)
        {
            if (!GlobalObjectId.TryParse(id, out var gid)) return null;
            return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid);
        }

        private static string ToId(Object obj)
        {
            if (obj == null) return null;
            var gid = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            // identifierType 0 means the object is not saved yet and has no stable id.
            return gid.identifierType != 0 ? gid.ToString() : null;
        }

        private void Commit()
        {
            Save(true);
            Changed?.Invoke();
        }
    }
}
