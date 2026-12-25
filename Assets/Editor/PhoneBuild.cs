using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>Writes the Xcode project. Run: Unity -batchmode -quit -buildTarget iOS -projectPath . -executeMethod Qarya.EditorTools.PhoneBuild.Ios</summary>
    public static class PhoneBuild
    {
        const string Icon = "Assets/UI/appicon.png", Folder = "Build/iOS/QaryaFarm", Id = "com.alhasan.qaryafarm";

        /// <summary>Google Play bundle, or an apk for trying out with QARYA_APK=1. Signed only when QARYA_KEYSTORE, QARYA_KEYSTORE_PASS and QARYA_KEY_ALIAS are set outside the project.</summary>
        public static void Android()
        {
            Common(NamedBuildTarget.Android);
            bool apk = System.Environment.GetEnvironmentVariable("QARYA_APK") == "1";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            if (int.TryParse(System.Environment.GetEnvironmentVariable("QARYA_BUILD"), out int number)) PlayerSettings.Android.bundleVersionCode = number;
            string store = System.Environment.GetEnvironmentVariable("QARYA_KEYSTORE");
            PlayerSettings.Android.useCustomKeystore = !string.IsNullOrEmpty(store);
            if (PlayerSettings.Android.useCustomKeystore)
            {
                PlayerSettings.Android.keystoreName = store;
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = System.Environment.GetEnvironmentVariable("QARYA_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = System.Environment.GetEnvironmentVariable("QARYA_KEY_ALIAS");
            }
            EditorUserBuildSettings.buildAppBundle = !apk;
            Directory.CreateDirectory("Build/Android");
            try { Build("android", BuildTarget.Android, "Build/Android/QaryaFarm." + (apk ? "apk" : "aab")); }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
                AssetDatabase.SaveAssets();
            }
        }

        public static void Ios()
        {
            Common(NamedBuildTarget.iOS);
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = false;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Folder);
            if (!Build("ios", BuildTarget.iOS, Folder)) EditorApplication.Exit(1);
        }

        static void Common(NamedBuildTarget target)
        {
            var import = (TextureImporter)AssetImporter.GetAtPath(Icon);
            import.textureType = TextureImporterType.Default;
            import.alphaSource = TextureImporterAlphaSource.None;
            import.textureCompression = TextureImporterCompression.Uncompressed;
            import.maxTextureSize = 1024;
            import.mipmapEnabled = false;
            import.SaveAndReimport();
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Icon) }, IconKind.Any);
            PlayerSettings.SetApplicationIdentifier(target, Id);
            PlayerSettings.bundleVersion = "1.0";
        }

        static bool Build(string name, BuildTarget target, string path)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Farm.unity" }, locationPathName = path, target = target, options = BuildOptions.None
            });
            Debug.Log($"QARYA {name} {report.summary.result}, errors: {report.summary.totalErrors}");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
