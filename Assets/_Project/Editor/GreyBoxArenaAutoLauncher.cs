#if UNITY_EDITOR
using System.IO;
using UnityEditor;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Runs once automatically when the Unity project is opened for the very first time:
    /// generates MVP ScriptableObjects, AnimeCel materials, and the playable GreyBoxArena scene
    /// so the developer can press Play immediately with zero manual wiring.
    /// </summary>
    [InitializeOnLoad]
    public static class GreyBoxArenaAutoLauncher
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/GreyBoxArena.unity";

        static GreyBoxArenaAutoLauncher()
        {
            EditorApplication.delayCall += RunFirstTimeSetupIfNeeded;
        }

        private static void RunFirstTimeSetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(SCENE_PATH)) return;

            GreyBoxArenaSceneBuilder.BuildPlayableArena();
        }
    }
}
#endif
