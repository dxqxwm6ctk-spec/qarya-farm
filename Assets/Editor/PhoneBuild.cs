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
        const string Icon = "Assets/UI/appicon.png", Folder = "Build/iOS/QaryaFarm";

        public static void Ios()
        {
            var import = (TextureImporter)AssetImporter.GetAtPath(Icon);
            import.textureType = TextureImporterType.Default;
            import.alphaSource = TextureImporterAlphaSource.None;
            import.textureCompression = TextureImporterCompression.Uncompressed;
            import.maxTextureSize = 1024;
            import.mipmapEnabled = false;
            import.SaveAndReimport();
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Icon) }, IconKind.Any);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.alhasan.qaryafarm");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = false;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Farm.unity" }, locationPathName = Folder, target = BuildTarget.iOS, options = BuildOptions.None
            });
            Debug.Log($"QARYA ios {report.summary.result}, errors: {report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
