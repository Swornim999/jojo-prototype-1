using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// StarPlatinum.fbx has no bones, so it cannot play the fighter animations. This builds a Humanoid
// copy of it: a skeleton placed inside the T-pose, skin weights worked out from vertex positions,
// and hands curled into fists. The joint positions fit this one model only.
public static class StarPlatinumRigBuilder
{
    const string Source = "Assets/Jojo/Prefabs/StarPlatinum.prefab";
    const string Folder = "Assets/Jojo/Rigged";
    public const string PrefabPath = Folder + "/StarPlatinumRigged.prefab";
    const string MeshPath = Folder + "/StarPlatinumMeshes.asset";
    const string AvatarPath = Folder + "/StarPlatinumAvatar.asset";

    // name, parent, position in the T-pose. The model faces +Z, so its left side is -X.
    static List<(string name, string parent, Vector3 at)> Joints()
    {
        var list = new List<(string, string, Vector3)>
        {
            ("Hips", null, new Vector3(0f, 0.98f, 0f)),
            ("Spine", "Hips", new Vector3(0f, 1.08f, 0f)),
            ("Chest", "Spine", new Vector3(0f, 1.24f, 0f)),
            ("Neck", "Chest", new Vector3(0f, 1.50f, 0f)),
            ("Head", "Neck", new Vector3(0f, 1.57f, 0.01f)),
        };
        foreach (var (side, s) in new[] { ("Left", -1f), ("Right", 1f) })
        {
            list.Add((side + "Shoulder", "Chest", new Vector3(s * 0.07f, 1.44f, 0f)));
            list.Add((side + "UpperArm", side + "Shoulder", new Vector3(s * 0.21f, 1.43f, 0f)));
            list.Add((side + "LowerArm", side + "UpperArm", new Vector3(s * 0.46f, 1.42f, -0.01f)));
            list.Add((side + "Hand", side + "LowerArm", new Vector3(s * 0.73f, 1.42f, 0f)));
            list.Add((side + "UpperLeg", "Hips", new Vector3(s * 0.095f, 0.95f, 0f)));
            list.Add((side + "LowerLeg", side + "UpperLeg", new Vector3(s * 0.095f, 0.52f, 0.005f)));
            list.Add((side + "Foot", side + "LowerLeg", new Vector3(s * 0.095f, 0.09f, -0.01f)));
            list.Add((side + "Toes", side + "Foot", new Vector3(s * 0.095f, 0.02f, 0.09f)));
        }
        return list;
    }

    static float Blend(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

    // Which one or two bones a vertex follows. t is the share of the second bone.
    public static (string a, string b, float t) Weigh(Vector3 p)
    {
        float ax = Mathf.Abs(p.x);
        string side = p.x < 0f ? "Left" : "Right";

        if (ax > 0.17f && p.y > 1.2f && p.y < 1.66f) // arms
        {
            if (ax < 0.32f) return ("Chest", side + "UpperArm", Blend(0.17f, 0.30f, ax));
            if (ax < 0.60f) return (side + "UpperArm", side + "LowerArm", Blend(0.42f, 0.50f, ax));
            return (side + "LowerArm", side + "Hand", Blend(0.70f, 0.75f, ax));
        }
        if (p.y >= 1.46f) return ("Chest", "Head", Blend(1.50f, 1.57f, p.y));
        if (p.y >= 1.18f) return ("Spine", "Chest", Blend(1.18f, 1.30f, p.y));
        if (p.y >= 1.03f) return ("Hips", "Spine", Blend(1.03f, 1.16f, p.y));
        if (ax < 0.025f && p.y > 0.6f) return ("Hips", "Hips", 0f); // the hanging cloth
        if (p.y > 0.70f) return ("Hips", side + "UpperLeg", 1f - Blend(0.86f, 1.02f, p.y));
        if (p.y > 0.30f) return (side + "UpperLeg", side + "LowerLeg", 1f - Blend(0.47f, 0.57f, p.y));
        return (side + "LowerLeg", side + "Foot", 1f - Blend(0.07f, 0.15f, p.y));
    }

    // Folds the open T-pose hand: everything past the knuckles rolls under
    static Vector3 Curl(Vector3 p)
    {
        const float knuckle = 0.84f;
        float ax = Mathf.Abs(p.x), s = Mathf.Sign(p.x);
        if (ax <= knuckle || p.y < 1.2f) return p;
        float past = ax - knuckle;
        var pivot = new Vector3(s * knuckle, 1.40f, p.z);
        var shortened = new Vector3(s * (knuckle + past * 0.45f), p.y, p.z);
        float bend = Mathf.Clamp01(past / 0.09f) * 165f;
        return pivot + Quaternion.AngleAxis(-s * bend, Vector3.forward) * (shortened - pivot);
    }

    [MenuItem("Jojolion/Build Star Platinum Rig")]
    public static GameObject Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Jojo", "Rigged");

        var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
        source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var root = new GameObject("StarPlatinumRigged");
        try
        {
            var joints = Joints();
            var bones = new Dictionary<string, Transform>();
            foreach (var (name, parent, at) in joints)
            {
                var bone = new GameObject(name).transform;
                bone.SetParent(parent == null ? root.transform : bones[parent], false);
                bone.position = at;
                bones[name] = bone;
            }
            var boneList = joints.Select(j => bones[j.name]).ToArray();
            var index = joints.Select((j, i) => (j.name, i)).ToDictionary(x => x.name, x => x.i);
            var bindposes = boneList.Select(b => b.worldToLocalMatrix).ToArray();

            AssetDatabase.DeleteAsset(MeshPath);
            bool first = true;
            foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name == "Cube") continue; // a leftover box in the file, not part of the body
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = Object.Instantiate(filter.sharedMesh);
                mesh.name = renderer.name;

                var toWorld = renderer.transform.localToWorldMatrix;
                var original = filter.sharedMesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
                mesh.vertices = original.Select(Curl).ToArray();
                mesh.normals = filter.sharedMesh.normals.Select(n => toWorld.inverse.transpose.MultiplyVector(n).normalized).ToArray();
                mesh.boneWeights = original.Select(p =>
                {
                    var (a, b, t) = Weigh(p); // weighed before curling, so the fingers stay with the hand
                    var w = new BoneWeight { boneIndex0 = index[a], weight0 = 1f - t, boneIndex1 = index[b], weight1 = t };
                    if (t > 0.5f) w = new BoneWeight { boneIndex0 = index[b], weight0 = t, boneIndex1 = index[a], weight1 = 1f - t };
                    return w;
                }).ToArray();
                mesh.bindposes = bindposes;
                mesh.RecalculateBounds();

                if (first) AssetDatabase.CreateAsset(mesh, MeshPath);
                else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
                first = false;

                var skin = new GameObject(renderer.name).AddComponent<SkinnedMeshRenderer>();
                skin.transform.SetParent(root.transform, false);
                skin.sharedMesh = mesh;
                skin.bones = boneList;
                skin.rootBone = bones["Hips"];
                skin.sharedMaterials = renderer.sharedMaterials;
                skin.updateWhenOffscreen = true;
            }

            var human = joints.Select(j =>
            {
                var bone = new HumanBone { humanName = j.name, boneName = j.name };
                bone.limit.useDefaultValues = true;
                return bone;
            }).ToArray();
            var skeleton = root.GetComponentsInChildren<Transform>()
                .Where(t => t.GetComponent<Renderer>() == null)
                .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale })
                .ToArray();
            var avatar = AvatarBuilder.BuildHumanAvatar(root, new HumanDescription
            {
                human = human, skeleton = skeleton,
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f,
            });
            if (!avatar.isValid || !avatar.isHuman)
                throw new System.InvalidOperationException("Star Platinum did not make a valid Humanoid avatar.");
            avatar.name = "StarPlatinumAvatar";
            AssetDatabase.DeleteAsset(AvatarPath);
            AssetDatabase.CreateAsset(avatar, AvatarPath);

            root.AddComponent<Animator>().avatar = avatar;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(root);
        }
    }
}
