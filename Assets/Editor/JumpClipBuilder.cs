using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Builds an original Humanoid jump animation from the fighting idle pose: push off, tuck the knees,
// then reach down to land. The Rigidbody moves the body up and down; this clip only poses it.
// A downloaded "X Bot@Jump.fbx" takes priority over this clip.
public static class JumpClipBuilder
{
    public const string ClipPath = "Assets/Mixamo/Jump.anim";

    // One key pose: the time, and how far each muscle moves away from the standing pose (-1 to 1 units)
    struct Key
    {
        public float time, upperLeg, knee, foot, armRaise, elbow, spine;
        public float kneeRight; // extra bend for the right leg, so the legs do not look like twins
    }

    // Timed for the default jump, which is about 0.67 s in the air
    static readonly Key[] Keys =
    {
        new Key { time = 0.00f, upperLeg = -0.20f, knee = -0.35f, foot =  0.15f, armRaise = -0.05f, spine =  0.15f },
        new Key { time = 0.10f, upperLeg =  0.05f, knee =  0.10f, foot = -0.35f, armRaise =  0.20f, elbow = -0.05f, spine = -0.05f },
        new Key { time = 0.32f, upperLeg = -0.70f, knee = -1.10f, foot = -0.10f, armRaise =  0.25f, elbow = -0.15f, spine =  0.15f, kneeRight = -0.25f },
        new Key { time = 0.52f, upperLeg = -0.25f, knee = -0.35f, foot =  0.00f, armRaise =  0.18f, elbow = -0.05f, spine =  0.08f, kneeRight = -0.15f },
        new Key { time = 0.66f, upperLeg = -0.12f, knee = -0.18f, foot =  0.10f, armRaise =  0.05f, spine =  0.10f },
    };

    public static AnimationClip Build(AnimationClip idle)
    {
        HumanPose stand = SamplePose(idle);

        var curves = new Dictionary<string, AnimationCurve>();
        foreach (var key in Keys)
        {
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                string muscle = HumanTrait.MuscleName[i];
                Add(curves, PropertyFor(muscle), key.time, stand.muscles[i] + OffsetFor(muscle, key));
            }

            // The body stays where it stands: the same centre and rotation at every key
            Add(curves, "RootT.x", key.time, 0f);
            Add(curves, "RootT.y", key.time, stand.bodyPosition.y);
            Add(curves, "RootT.z", key.time, 0f);
            Add(curves, "RootQ.x", key.time, stand.bodyRotation.x);
            Add(curves, "RootQ.y", key.time, stand.bodyRotation.y);
            Add(curves, "RootQ.z", key.time, stand.bodyRotation.z);
            Add(curves, "RootQ.w", key.time, stand.bodyRotation.w);
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        clip.ClearCurves();
        clip.frameRate = 30f;
        foreach (var pair in curves)
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key), pair.Value);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.loopBlendOrientation = true;
        settings.loopBlendPositionY = true;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionY = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, ClipPath);
        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssets();
        return clip;
    }

    public static HumanPose SamplePose(AnimationClip clip)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mixamo/X Bot.fbx");
        var copy = Object.Instantiate(model);
        copy.hideFlags = HideFlags.HideAndDontSave;
        copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var animator = copy.GetComponent<Animator>();

        clip.SampleAnimation(copy, 0f);
        var handler = new HumanPoseHandler(animator.avatar, copy.transform);
        var pose = new HumanPose();
        handler.GetHumanPose(ref pose);

        handler.Dispose();
        Object.DestroyImmediate(copy);
        return pose;
    }

    static float OffsetFor(string muscle, Key key)
    {
        bool right = muscle.StartsWith("Right");
        if (muscle.EndsWith("Upper Leg Front-Back")) return key.upperLeg + (right ? key.kneeRight * 0.5f : 0f);
        if (muscle.EndsWith("Lower Leg Stretch")) return key.knee + (right ? key.kneeRight : 0f);
        if (muscle.EndsWith("Foot Up-Down")) return key.foot;
        if (muscle.EndsWith("Arm Down-Up") && !muscle.Contains("Forearm")) return key.armRaise;
        if (muscle.EndsWith("Forearm Stretch")) return key.elbow;
        if (muscle == "Spine Front-Back") return key.spine;
        return 0f;
    }

    // Unity's clip property names differ from the muscle names for fingers only
    public static string PropertyFor(string muscle)
    {
        string[] words = muscle.Split(' ');
        string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
        if (words.Length > 2 && fingers.Contains(words[1]))
            return words[0] + "Hand." + words[1] + "." + string.Join(" ", words.Skip(2));
        return muscle;
    }

    public static void Add(Dictionary<string, AnimationCurve> curves, string property, float time, float value)
    {
        if (!curves.TryGetValue(property, out var curve)) curves[property] = curve = new AnimationCurve();
        curve.AddKey(time, value);
    }
}
