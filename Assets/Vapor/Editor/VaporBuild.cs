using UnityEditor;
using UnityEditor.Build.Reporting;

namespace VaporStore.EditorTools
{
    public static class VaporBuild
    {
#if UNITY_EDITOR_OSX // other computers may not have the Mac part of Unity
        /// Builds/Vapor.app for Intel and Apple Silicon.
        [MenuItem("Vapor/Build for Mac")]
        public static void Mac()
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            Build("Builds/Vapor.app", BuildTarget.StandaloneOSX);
        }
#endif

        /// Builds/Windows/Vapor.exe; the whole folder belongs to the game.
        [MenuItem("Vapor/Build for Windows")]
        public static void Windows() => Build("Builds/Windows/Vapor.exe", BuildTarget.StandaloneWindows64);

        static void Build(string path, BuildTarget target)
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Vapor/Scenes/Vapor.unity" }, locationPathName = path, target = target });
            if (r.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed: " + r.summary.totalErrors + " errors");
        }
    }
}
