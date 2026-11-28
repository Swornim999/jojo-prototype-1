using NUnit.Framework;
using UnityEngine;

public class SummonPoseTests
{
    [Test]
    public void ThePoseLastsTwoSeconds()
    {
        var go = new GameObject("user");
        Assert.AreEqual(2f, go.AddComponent<StandSummon>().poseTime);
        Object.DestroyImmediate(go);
    }

    // what the user would play, seconds of pose left, expected
    [TestCase("Idle", 1.5f, "PosePoint")]
    [TestCase("Walk", 1.5f, "PosePoint")]
    [TestCase("WalkBack", 1.5f, "PosePoint")]
    [TestCase("Idle", 0f, "Idle")]
    [TestCase("StepBack", 1.5f, "StepBack")]   // still walking to the spot
    [TestCase("Hit", 1.5f, "Hit")]             // being hurt matters more than posing
    [TestCase("Stunned", 1.5f, "Stunned")]
    [TestCase("Death", 1.5f, "Death")]
    public void ThePoseOnlyReplacesCalmAnimations(string normal, float left, string expected)
    {
        Assert.AreEqual(expected, StandSummon.PoseOr(normal, left, "PosePoint"));
    }

#if UNITY_EDITOR
    [TestCase("PosePoint")]
    [TestCase("PoseEmbrace")]
    public void TheControllerHasThePoseAndItPlaysOnce(string stateName)
    {
        var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
            "Assets/Mixamo/FighterAnimation.controller");
        foreach (var child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name != stateName) continue;
            var clip = (AnimationClip)child.state.motion;
            Assert.IsFalse(clip.isLooping);
            Assert.AreEqual(2f, clip.length, 0.05f);
            return;
        }
        Assert.Fail("No state called " + stateName);
    }
#endif
}
