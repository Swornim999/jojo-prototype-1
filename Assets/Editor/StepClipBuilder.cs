using UnityEditor;
using UnityEngine;

// Turns the walk cycle into ONE clip of two steps that plays once, without looping.
// Playing the walk in reverse gives the backward version.
public static class StepClipBuilder
{
    const float Cycles = 1f;       // one walk cycle is two steps
    const float FrameRate = 30f;

    public static AnimationClip Build(AnimationClip walk, string name, bool forward)
    {
        string path = "Assets/Mixamo/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        clip.ClearCurves();
        clip.frameRate = FrameRate;

        float total = walk.length * Cycles;
        int frames = Mathf.RoundToInt(total * FrameRate);

        foreach (var binding in AnimationUtility.GetCurveBindings(walk))
        {
            var source = AnimationUtility.GetEditorCurve(walk, binding);
            // The Rigidbody and StandSummon do the travelling, so the clip must not move sideways
            bool travel = binding.propertyName == "RootT.x" || binding.propertyName == "RootT.z";

            var curve = new AnimationCurve();
            for (int i = 0; i <= frames; i++)
            {
                float time = total * i / frames;
                float sample = Mathf.Repeat(forward ? time : total - time, walk.length);
                curve.AddKey(time, travel ? 0f : source.Evaluate(sample));
            }
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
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
