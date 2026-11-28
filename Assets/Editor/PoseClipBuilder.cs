using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Builds an original Humanoid death animation from the fighting idle pose: the knees give way,
// the body tips backward and ends lying flat on its back, as if asleep.
// A downloaded "X Bot@Death.fbx" takes priority over it.
public static class PoseClipBuilder
{
    // Muscle values that a key pose sets. Anything not listed keeps the standing value.
    class Pose
    {
        public float time;
        public float tip;              // degrees the whole body tips backward (90 = flat on its back)
        public float sideSway;         // degrees the whole body leans sideways
        public float? hipHeight;       // body centre height (empty = standing height)
        public Dictionary<string, float> muscles = new Dictionary<string, float>();

        // Sets a muscle on both sides
        public Pose Both(string muscle, float value)
        {
            muscles["Left " + muscle] = value;
            muscles["Right " + muscle] = value;
            return this;
        }

        public Pose Set(string muscle, float value)
        {
            muscles[muscle] = value;
            return this;
        }
    }

    // Arms hanging loosely at the sides
    static Pose LooseArms(Pose pose, float down) => pose
        .Both("Arm Down-Up", down)
        .Both("Arm Front-Back", 0.25f)
        .Both("Forearm Stretch", 0.75f)
        .Both("Hand Down-Up", 0f);

    public static AnimationClip Death(AnimationClip idle)
    {
        var keys = new List<Pose>
        {
            new Pose { time = 0f },
            // the knees give way and the head rolls back
            LooseArms(new Pose { time = 0.35f, tip = 12f, hipHeight = 0.9f }, -0.4f)
                .Both("Lower Leg Stretch", 0.25f).Both("Upper Leg Front-Back", 0.4f)
                .Set("Head Nod Down-Up", 0.35f),
            // falling
            LooseArms(new Pose { time = 0.65f, tip = 58f, hipHeight = 0.62f }, -0.25f)
                .Both("Lower Leg Stretch", 0.5f).Both("Upper Leg Front-Back", 0.45f)
                .Set("Head Nod Down-Up", -0.2f),
            Flat(0.92f, 0.12f),
            Flat(1.04f, 0.17f), // a small bounce
            Flat(1.2f, 0.12f),
            Flat(1.6f, 0.12f),
        };
        return Save("Assets/Mixamo/Death.anim", idle, keys, loop: false);
    }

    // Lying on the back: legs straight and slightly apart, arms resting by the sides, head level
    static Pose Flat(float time, float hipHeight) =>
        LooseArms(new Pose { time = time, tip = 90f, hipHeight = hipHeight }, -0.55f)
            .Both("Upper Leg Front-Back", 0.6f).Both("Lower Leg Stretch", 1f).Both("Upper Leg In-Out", -0.12f)
            .Both("Foot Up-Down", 0f).Both("Upper Leg Twist In-Out", 0f).Both("Lower Leg Twist In-Out", 0f)
            .Set("Spine Front-Back", 0f).Set("Spine Left-Right", 0f).Set("Spine Twist Left-Right", 0f)
            .Set("Chest Front-Back", 0f).Set("Chest Left-Right", 0f).Set("Chest Twist Left-Right", 0f)
            .Set("UpperChest Front-Back", 0f).Set("UpperChest Twist Left-Right", 0f)
            .Set("Neck Nod Down-Up", 0f).Set("Neck Tilt Left-Right", 0f).Set("Neck Turn Left-Right", 0f)
            .Set("Head Nod Down-Up", 0f).Set("Head Tilt Left-Right", 0.2f).Set("Head Turn Left-Right", 0.25f);

    static AnimationClip Save(string path, AnimationClip idle, List<Pose> keys, bool loop)
    {
        HumanPose stand = JumpClipBuilder.SamplePose(idle);
        // The guard stance is turned a little; a body lying down should lie straight along the fight line
        Quaternion straight = Quaternion.identity;

        var curves = new Dictionary<string, AnimationCurve>();
        foreach (var key in keys)
        {
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                string muscle = HumanTrait.MuscleName[i];
                float value = key.muscles.TryGetValue(muscle, out float set) ? set : stand.muscles[i];
                JumpClipBuilder.Add(curves, JumpClipBuilder.PropertyFor(muscle), key.time, value);
            }

            // Turn from the stance toward straight as the body goes down, then tip it backward
            Quaternion facing = Quaternion.Slerp(stand.bodyRotation, straight, Mathf.Clamp01(key.tip / 60f));
            Quaternion body = Quaternion.AngleAxis(-key.tip, Vector3.right)
                              * Quaternion.AngleAxis(key.sideSway, Vector3.forward) * facing;

            JumpClipBuilder.Add(curves, "RootT.x", key.time, 0f);
            JumpClipBuilder.Add(curves, "RootT.y", key.time, key.hipHeight ?? stand.bodyPosition.y);
            JumpClipBuilder.Add(curves, "RootT.z", key.time, 0f);
            JumpClipBuilder.Add(curves, "RootQ.x", key.time, body.x);
            JumpClipBuilder.Add(curves, "RootQ.y", key.time, body.y);
            JumpClipBuilder.Add(curves, "RootQ.z", key.time, body.z);
            JumpClipBuilder.Add(curves, "RootQ.w", key.time, body.w);
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        clip.ClearCurves();
        clip.frameRate = 30f;
        foreach (var pair in curves)
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key), pair.Value);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.loopBlendOrientation = true;
        settings.loopBlendPositionY = true;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionY = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, path);
        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssets();
        return clip;
    }
}
