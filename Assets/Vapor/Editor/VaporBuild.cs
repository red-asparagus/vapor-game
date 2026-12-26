using UnityEditor;
using UnityEditor.Build;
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

        /// The test with the slot machine, next to the normal game. Only for this kind of Mac, because that builds faster.
        [MenuItem("Vapor/Build slots test for Mac")]
        public static void MacSlots()
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64;
            Build("Builds/VaporSlots.app", BuildTarget.StandaloneOSX);
        }
#endif

        /// Builds/Windows/Vapor.exe; the whole folder belongs to the game.
        [MenuItem("Vapor/Build for Windows")]
        public static void Windows() => Build("Builds/Windows/Vapor.exe", BuildTarget.StandaloneWindows64);

        /// Builds/Web, made small. Its files are packed with Brotli: the server has to send .br files with "Content-Encoding: br".
        [MenuItem("Vapor/Build for Web")]
        public static void Web()
        {
            var web = NamedBuildTarget.WebGL; bool splash = PlayerSettings.SplashScreen.show;
            PlayerSettings.WebGL.template = "PROJECT:Vapor";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // a new version never meets old files in a cache
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.stripEngineCode = true;
#if UNITY_WEBGL
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
#endif
            // The page has its own loading screen
            PlayerSettings.SplashScreen.show = false;
            try { Build("Builds/Web", BuildTarget.WebGL); } finally { PlayerSettings.SplashScreen.show = splash; }
        }

        static void Build(string path, BuildTarget target)
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Vapor/Scenes/Vapor.unity" }, locationPathName = path, target = target });
            if (r.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed: " + r.summary.totalErrors + " errors");
        }
    }
}
