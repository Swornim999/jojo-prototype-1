using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Builds two original dazed animations. Instead of guessing muscle numbers, it poses the bones of
// the model (bending the back, reaching a hand to the head) and records the result.
//   Stunned:      the user doubles over, looks at the ground and holds their head with one hand
//   StunnedStand: the Stand leans far forward, head down and arms hanging, as if about to fall
public static class StunClipBuilder
{
    const float Length = 1.6f;
    const int Steps = 8;

    public static AnimationClip HoldingHead(AnimationClip idle) =>
        Build("Assets/Mixamo/Stunned.anim", idle, rig =>
        {
            rig.BendKnees(18f);
            rig.Lean(spine: 16f, chest: 14f, neck: 18f, head: 24f);
            rig.HangArm(left: true);
            rig.HandToForehead(); // the right arm, which is the one the side camera sees
        });

    public static AnimationClip AboutToFall(AnimationClip idle) =>
        Build("Assets/Mixamo/StunnedStand.anim", idle, rig =>
        {
            rig.BendKnees(26f);
            rig.Lean(spine: 28f, chest: 20f, neck: 22f, head: 26f);
            rig.HangArm(left: true);
            rig.HangArm(left: false);
        });

    // A copy of the model that can be posed bone by bone. It faces +Z.
    public class Rig
    {
        public Animator animator;
        public float sway; // -1 to 1, rocks the body a little during the loop
        public float phase; // 0 to 1, how far through the loop this pose is

        Transform Bone(HumanBodyBones id) => animator.GetBoneTransform(id);

        // Positive degrees bend a bone forward
        static void Pitch(Transform bone, float degrees) =>
            bone.rotation = Quaternion.AngleAxis(degrees, Vector3.right) * bone.rotation;

        // Turns a bone so that the line from it to its child points along "direction"
        static void Aim(Transform bone, Transform child, Vector3 direction) =>
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;

        public void Lean(float spine, float chest, float neck, float head)
        {
            Pitch(Bone(HumanBodyBones.Spine), spine + sway * 3f);
            Pitch(Bone(HumanBodyBones.Chest), chest);
            Pitch(Bone(HumanBodyBones.Neck), neck);
            Pitch(Bone(HumanBodyBones.Head), head - sway * 4f);

            var back = Bone(HumanBodyBones.Spine);
            back.rotation = Quaternion.AngleAxis(sway * 4f, Vector3.forward) * back.rotation;
        }

        // Bends both knees, then lowers the hips so the feet stay on the floor
        public void BendKnees(float degrees)
        {
            float floor = LowestFoot();
            foreach (bool left in new[] { true, false })
            {
                Pitch(Bone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg), -degrees);
                Pitch(Bone(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg), degrees * 2f);
                Pitch(Bone(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), -degrees);
            }
            Bone(HumanBodyBones.Hips).position += Vector3.up * (floor - LowestFoot());
        }

        float LowestFoot() => Mathf.Min(Bone(HumanBodyBones.LeftFoot).position.y,
                                        Bone(HumanBodyBones.RightFoot).position.y);

        public void HangArm(bool left)
        {
            var upper = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var lower = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var hand = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            float outward = left ? -0.12f : 0.12f;

            Aim(upper, lower, new Vector3(outward, -1f, 0.1f + sway * 0.08f));
            Aim(lower, hand, new Vector3(outward * 0.3f, -1f, 0.2f + sway * 0.12f));
        }

        public void HandToForehead()
        {
            // just in front of the face; the hand bone is at the wrist, so aim a little to the side
            Vector3 target = Bone(HumanBodyBones.Head).position + new Vector3(0.07f, 0.04f, 0.12f);
            // the elbow points down, out to the side and forward
            Reach(false, target, new Vector3(0.7f, -0.7f, 0.35f));
        }

        public float time; // seconds from the start of the clip

        // Where a point lies, measured from a bone
        public Vector3 From(HumanBodyBones id, float x, float y, float z) => Bone(id).position + new Vector3(x, y, z);

        // Moves the feet apart for a wider stance
        public void Spread(float degrees)
        {
            var left = Bone(HumanBodyBones.LeftUpperLeg);
            var right = Bone(HumanBodyBones.RightUpperLeg);
            left.rotation = Quaternion.AngleAxis(-degrees, Vector3.forward) * left.rotation;
            right.rotation = Quaternion.AngleAxis(degrees, Vector3.forward) * right.rotation;
        }

        // Turns the whole body round, feet included
        public void TurnBody(float degrees)
        {
            var hips = Bone(HumanBodyBones.Hips);
            hips.rotation = Quaternion.AngleAxis(degrees, Vector3.up) * hips.rotation;
        }

        public void TurnHead(float degrees)
        {
            var head = Bone(HumanBodyBones.Head);
            head.rotation = Quaternion.AngleAxis(degrees, Vector3.up) * head.rotation;
        }

        // Turns the whole upper body to the left or right
        public void Twist(float degrees)
        {
            var chest = Bone(HumanBodyBones.Chest);
            chest.rotation = Quaternion.AngleAxis(degrees, Vector3.up) * chest.rotation;
        }

        // A straight punch: amount 0 = fist pulled back by the shoulder, 1 = arm fully out
        public void Punch(bool left, float amount)
        {
            var shoulder = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm).position;
            float side = left ? -1f : 1f;
            Vector3 pulled = shoulder + new Vector3(side * 0.06f, -0.12f, 0.12f);
            Vector3 extended = shoulder + new Vector3(-side * 0.12f, -0.02f, 0.65f);
            Reach(left, Vector3.Lerp(pulled, extended, amount), new Vector3(side * 0.6f, -0.8f, -0.2f));
        }

        // Two-bone reach: places the elbow so that the hand arrives at the target
        public void Reach(bool left, Vector3 target, Vector3 elbowSide)
        {
            var upper = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var lower = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var hand = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);

            Vector3 shoulder = upper.position;

            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, hand.position);
            Vector3 toTarget = target - shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
            Vector3 direction = toTarget.normalized;

            Vector3 pole = Vector3.ProjectOnPlane(elbowSide, direction).normalized;
            float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            Vector3 elbow = shoulder + direction * (a * cos) + pole * (a * Mathf.Sqrt(1f - cos * cos));

            Aim(upper, lower, elbow - shoulder);
            Aim(lower, hand, target - lower.position);
        }
    }

    public static AnimationClip Build(string path, AnimationClip idle, Action<Rig> shape,
                                      float length = Length, int steps = Steps, bool loop = true,
                                      Action<float, float[]> fingers = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mixamo/X Bot.fbx");
        HumanPose stance = JumpClipBuilder.SamplePose(idle);
        var curves = new Dictionary<string, AnimationCurve>();

        for (int i = 0; i <= steps; i++)
        {
            float time = length * i / steps;

            var copy = UnityEngine.Object.Instantiate(model);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = copy.GetComponent<Animator>();
            var handler = new HumanPoseHandler(animator.avatar, copy.transform);

            // Start from a plain upright stance, so only the bending below shapes the pose
            var pose = Upright(stance);
            handler.SetHumanPose(ref pose);

            // The last key repeats the first, so the loop has no jump
            float phase = loop ? (float)(i % steps) / steps : (float)i / steps;
            shape(new Rig { animator = animator, time = time, phase = phase, sway = Mathf.Sin(phase * Mathf.PI * 2f) });
            handler.GetHumanPose(ref pose);
            fingers?.Invoke(time, pose.muscles); // finger shapes are easiest to set as muscle values

            for (int m = 0; m < HumanTrait.MuscleCount; m++)
                JumpClipBuilder.Add(curves, JumpClipBuilder.PropertyFor(HumanTrait.MuscleName[m]), time, pose.muscles[m]);

            JumpClipBuilder.Add(curves, "RootT.x", time, 0f);
            JumpClipBuilder.Add(curves, "RootT.y", time, pose.bodyPosition.y);
            JumpClipBuilder.Add(curves, "RootT.z", time, 0f);
            JumpClipBuilder.Add(curves, "RootQ.x", time, pose.bodyRotation.x);
            JumpClipBuilder.Add(curves, "RootQ.y", time, pose.bodyRotation.y);
            JumpClipBuilder.Add(curves, "RootQ.z", time, pose.bodyRotation.z);
            JumpClipBuilder.Add(curves, "RootQ.w", time, pose.bodyRotation.w);

            handler.Dispose();
            UnityEngine.Object.DestroyImmediate(copy);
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

    // The standing pose with the guard stance removed: straight legs and back, facing forward
    static HumanPose Upright(HumanPose stance)
    {
        var muscles = new float[HumanTrait.MuscleCount];
        for (int m = 0; m < muscles.Length; m++)
        {
            string name = HumanTrait.MuscleName[m];
            bool finger = name.Contains("Thumb") || name.Contains("Index") || name.Contains("Middle")
                          || name.Contains("Ring") || name.Contains("Little");
            if (finger) muscles[m] = name.Contains("Spread") ? 0f : 0.35f; // relaxed, half-open hands
            else if (name.EndsWith("Upper Leg Front-Back")) muscles[m] = 0.6f;
            else if (name.EndsWith("Lower Leg Stretch")) muscles[m] = 1f;
            else if (name.EndsWith("Forearm Stretch")) muscles[m] = 0.8f;
        }
        return new HumanPose
        {
            bodyPosition = new Vector3(0f, stance.bodyPosition.y, 0f),
            bodyRotation = Quaternion.identity,
            muscles = muscles,
        };
    }
}
