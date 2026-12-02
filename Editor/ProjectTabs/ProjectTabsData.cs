using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    [FilePath("ProjectSettings/UnityUtilsProjectTabs.asset", FilePathAttribute.Location.ProjectFolder)]
    public class ProjectTabsData : ScriptableSingleton<ProjectTabsData>
    {
        [SerializeField] private List<string> guids = new List<string>();

        public static event System.Action Changed;

        public IReadOnlyList<string> Guids => guids;

        public bool Add(string guid)
        {
            if (string.IsNullOrEmpty(guid) || guids.Contains(guid)) return false;
            guids.Add(guid);
            Commit();
            return true;
        }

        public void Remove(string guid)
        {
            if (guids.Remove(guid)) Commit();
        }

        private void Commit()
        {
            Save(true);
            Changed?.Invoke();
        }
    }
}
