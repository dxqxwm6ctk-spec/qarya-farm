using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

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

        const string Rig = "Assets/Models/donkey_rig.txt";

        /// <summary>The bones written by Art/build_real_donkey.py: name, parent and joint.</summary>
        public static (string name, int parent, Vector3 at)[] DonkeyBones() => File.ReadAllLines(Rig).Select(l => l.Split(' ')).Where(q => q.Length == 5).Select(q =>
        {
            float V(int i) => float.Parse(q[i], CultureInfo.InvariantCulture);
            return (q[0], int.Parse(q[1]), new Vector3(V(2), V(3), V(4)));
        }).ToArray();

        /// <summary>The donkey carries its bone shares in four extra sets of texture coordinates; here they become bone weights.</summary>
        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith("Assets/Models/donkey_") || !File.Exists(Rig)) return;
            context.DependsOnSourceAsset(Rig);
            var filter = model.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            var sets = Enumerable.Range(1, 4).Select(i => { var l = new List<Vector2>(); mesh.GetUVs(i, l); return l; }).ToArray();
            if (sets.Any(l => l.Count != mesh.vertexCount)) return;
            mesh.boneWeights = Enumerable.Range(0, mesh.vertexCount).Select(i => new BoneWeight
            {
                boneIndex0 = Mathf.RoundToInt(sets[0][i].x), boneIndex1 = Mathf.RoundToInt(sets[0][i].y), boneIndex2 = Mathf.RoundToInt(sets[2][i].x), boneIndex3 = Mathf.RoundToInt(sets[2][i].y),
                weight0 = sets[1][i].x, weight1 = sets[1][i].y, weight2 = sets[3][i].x, weight3 = sets[3][i].y
            }).ToArray();
            mesh.bindposes = DonkeyBones().Select(b => Matrix4x4.Translate(-b.at) * filter.transform.localToWorldMatrix).ToArray();
            mesh.uv2 = mesh.uv3 = mesh.uv4 = mesh.uv5 = null;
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
            if (assetPath.EndsWith(".png")) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.42f; importer.wrapMode = TextureWrapMode.Clamp; }
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var phone in new[] { "Android", "iPhone" })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = phone, overridden = true, maxTextureSize = 2048, format = assetPath.Contains("_normal") ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6 });
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("music") && !assetPath.Contains("ambience")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
