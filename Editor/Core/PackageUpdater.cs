using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Git packages are not auto-updated. Dropping the lock entry makes Package Manager fetch the latest commit.
    public static class PackageUpdater
    {
        private const string PackageName = "com.koseongboy.unityutils";

        [MenuItem("Tools/UnityUtils/Update Package")]
        public static void Update()
        {
            var lockPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Packages", "packages-lock.json"));
            if (!File.Exists(lockPath))
            {
                Debug.LogWarning("UnityUtils: packages-lock.json not found.");
                return;
            }

            var text = File.ReadAllText(lockPath);
            var pattern = "\"" + Regex.Escape(PackageName) + "\"\\s*:\\s*\\{[^{}]*(\\{[^{}]*\\}[^{}]*)*\\},?";
            var updated = Regex.Replace(text, pattern, string.Empty, RegexOptions.Singleline);
            if (updated == text)
            {
                Debug.LogWarning("UnityUtils: no lock entry found (not installed from git?).");
                return;
            }

            // Removing the last entry can leave a dangling comma.
            updated = Regex.Replace(updated, ",(\\s*\\})", "$1");
            File.WriteAllText(lockPath, updated);
            Debug.Log("UnityUtils: updating package to the latest commit...");
            Client.Resolve();
        }
    }
}
