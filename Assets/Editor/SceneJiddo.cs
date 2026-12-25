using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Qarya.EditorTools
{
    public static partial class SceneBuilder
    {
        /// <summary>Grandpa: clothes, skin and hair on one set of bones, a stick for his hand and an umbrella for the rain (Art/build_real_jiddo.py).</summary>
        static Villager Jiddo(string name)
        {
            var root = new GameObject(name).transform;
            var man = root.gameObject.AddComponent<Villager>();
            var plan = ModelImport.Bones("jiddo");
            var bones = plan.Select(b => new GameObject(b.name).transform).ToArray();
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].SetParent(plan[i].parent < 0 ? root : bones[plan[i].parent], false);
                bones[i].position = plan[i].at;
            }
            Mesh Shape(string part) => AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/{part}.fbx").OfType<Mesh>().FirstOrDefault() is { } m && m ? m : throw new System.IO.FileNotFoundException($"{part} is missing. Run Art/build_real_jiddo.py.");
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
                if (skin.sharedMesh.bindposes.Length != bones.Length) throw new System.InvalidOperationException($"{part} has no bone shares. Run Art/build_real_jiddo.py.");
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
            Wear("jiddo_robe", Cloth("cloth_cotton", 0.25f));
            Wear("jiddo_jacket", Cloth("cloth_tweed", 0.45f));
            Wear("jiddo_scarf", Cloth("cloth_shemagh", 0.3f));
            Wear("jiddo_agal", RealMat("cloth_rope"));
            Wear("jiddo_parts", RealMat("cloth_leather"));
            var skinMat = RealMat("jiddo_skin");
            skinMat.SetFloat("_Kind", 1); skinMat.EnableKeyword("_KIND_SKIN");
            var hairMat = RealMat("hair");
            hairMat.SetFloat("_Kind", 2); hairMat.EnableKeyword("_KIND_HAIR");
            hairMat.SetFloat("_Cull", 0);
            hairMat.SetFloat("_Fine", 1);
            var face = Wear("jiddo_skin", skinMat);
            var beard = Wear("jiddo_hair", hairMat);
            if (face.sharedMesh.blendShapeCount < 10 || beard.sharedMesh.blendShapeCount < 10) throw new System.InvalidOperationException("Grandpa's face cannot move. Run Art/build_real_jiddo.py.");
            var rig = root.gameObject.AddComponent<HumanRig>();
            rig.bones = bones;
            rig.faces = new[] { face, beard };
            rig.stick = Hold("Stick", "jiddo_cane", RealMat("cloth_wood"));
            rig.umbrella = Hold("Umbrella", "jiddo_umbrella", Cloth("cloth_cotton", 0.25f));
            rig.umbrella.gameObject.SetActive(false);
            man.human = rig;
            man.umbrella = rig.umbrella.gameObject;
            man.step = Clip("step");
            return man;
        }
    }
}
