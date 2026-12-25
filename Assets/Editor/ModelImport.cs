using UnityEditor;

namespace Qarya.EditorTools
{
    /// <summary>Generated models carry vertex colours and use the shared World material, so no per-model materials.</summary>
    class ModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
        }

        /// <summary>Baked pictures of the realistic pieces. Phones get half the size.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Textures/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = assetPath.Contains("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = assetPath.Contains("_color");
            importer.maxTextureSize = 4096;
            importer.anisoLevel = 8;
            if (assetPath.EndsWith(".png")) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.42f; importer.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var phone in new[] { "Android", "iPhone" })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = phone, overridden = true, maxTextureSize = 2048, format = assetPath.Contains("_normal") ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6 });
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("music") && !assetPath.Contains("ambience")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = UnityEngine.AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
