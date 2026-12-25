using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Qarya.EditorTools
{
    public static partial class SceneBuilder
    {
        /// <summary>Grandpa or grandma: clothes, skin and hair on one set of bones, a stick for his hand and an umbrella for the rain (Art/build_real_jiddo.py, build_real_teta.py). Grandma needs no stick.</summary>
        static Villager Elder(string name)
        {
            bool her = name == "teta";
            var root = new GameObject(name).transform;
            var man = root.gameObject.AddComponent<Villager>();
            var plan = ModelImport.Bones(name);
            var bones = plan.Select(b => new GameObject(b.name).transform).ToArray();
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].SetParent(plan[i].parent < 0 ? root : bones[plan[i].parent], false);
                bones[i].position = plan[i].at;
            }
            Mesh Shape(string part) => AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/{part}.fbx").OfType<Mesh>().FirstOrDefault() is { } m && m ? m : throw new System.IO.FileNotFoundException($"{part} is missing. Run Art/build_real_{name}.py.");
            Material Cloth(string set, float fuzz)
            {
                var mat = RealMat(set);
                mat.SetFloat("_Cull", 0);
                mat.SetFloat("_Flip", 1);   // the back of the cloth has its own light
                mat.SetFloat("_Fuzz", fuzz);
                return mat;
            }
            SkinnedMeshRenderer Wear(string part, Material mat)
            {
                var skin = new GameObject(part).AddComponent<SkinnedMeshRenderer>();
                skin.transform.SetParent(root, false);
                skin.sharedMesh = Shape(part);
                if (skin.sharedMesh.bindposes.Length != bones.Length) throw new System.InvalidOperationException($"{part} has no bone shares. Run Art/build_real_{name}.py.");
                skin.sharedMaterial = mat;
                skin.bones = bones;
                skin.rootBone = bones[0];
                skin.quality = SkinQuality.Bone4;
                skin.localBounds = new Bounds(Vector3.zero, new Vector3(2.2f, 2.4f, 2.2f));
                return skin;
            }
            Transform Hold(string label, string part, Material mat)
            {
                var thing = new GameObject(label);
                thing.transform.SetParent(root, false);
                thing.AddComponent<MeshFilter>().sharedMesh = Shape(part);
                thing.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return thing.transform;
            }
            if (her)
            {
                Wear("teta_robe", Cloth("cloth_cotton", 0.25f));
                Wear("teta_stitch", Cloth("cloth_tatreez", 0.2f));
                Wear("teta_scarf", Cloth("cloth_veil", 0.3f));
            }
            else
            {
                Wear("jiddo_robe", Cloth("cloth_cotton", 0.25f));
                Wear("jiddo_jacket", Cloth("cloth_tweed", 0.45f));
                Wear("jiddo_scarf", Cloth("cloth_shemagh", 0.3f));
                Wear("jiddo_agal", RealMat("cloth_rope"));
            }
            Wear(name + "_parts", RealMat("cloth_leather"));
            var skinMat = RealMat(name + "_skin");
            skinMat.SetFloat("_Kind", 1); skinMat.EnableKeyword("_KIND_SKIN");
            var hairMat = RealMat("hair");
            hairMat.SetFloat("_Kind", 2); hairMat.EnableKeyword("_KIND_HAIR");
            hairMat.SetFloat("_Cull", 0);
            hairMat.SetFloat("_Fine", 1);
            var face = Wear(name + "_skin", skinMat);
            var beard = Wear(name + "_hair", hairMat);
            if (face.sharedMesh.blendShapeCount < 10 || beard.sharedMesh.blendShapeCount < 10) throw new System.InvalidOperationException($"The face of {name} cannot move. Run Art/build_real_{name}.py.");
            var rig = root.gameObject.AddComponent<HumanRig>();
            rig.bones = bones;
            rig.faces = new[] { face, beard };
            if (!her) rig.stick = Hold("Stick", "jiddo_cane", RealMat("cloth_wood"));
            rig.umbrella = Hold("Umbrella", "jiddo_umbrella", Cloth("cloth_cotton", 0.25f));
            rig.umbrella.gameObject.SetActive(false);
            man.human = rig;
            man.umbrella = rig.umbrella.gameObject;
            man.step = Clip("step");
            return man;
        }
    }
}
