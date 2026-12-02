using UnityEditor;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    public static class UtilsMenu
    {
        [MenuItem("Tools/UnityUtils/About")]
        private static void About()
        {
            Debug.Log("UnityUtils is installed.");
        }
    }
}
