using NUnit.Framework;
using UnityEngine;

public class FighterFlairTests
{
    // A flinch or a fall must look exactly like its clip, with no added pose
    [TestCase("Hit")]
    [TestCase("Death")]
    public void ReactionsGetNoExtraPose(string state)
    {
        Assert.AreEqual(FighterFlair.Pose.None, FighterFlair.PoseFor(state));
    }

    [TestCase("Idle")]
    [TestCase("Walk")]
    [TestCase("Punch")]
    [TestCase("Heavy")]
    [TestCase("Ult")]
    public void StylishStatesGetAPose(string state)
    {
        Assert.AreNotEqual(FighterFlair.Pose.None, FighterFlair.PoseFor(state));
    }

    [Test]
    public void BoneOffsetIsNotStackedWhenTheAnimatorDidNotRewriteTheBone()
    {
        var bone = new GameObject("bone").transform;
        var offset = new FighterFlair.BoneOffset(bone);
        var turn = Quaternion.Euler(0f, 30f, 0f);

        offset.Apply(turn);
        offset.Apply(turn); // same frame data, like during a hit stop

        Assert.Less(Quaternion.Angle(bone.rotation, turn), 0.1f);
        Object.DestroyImmediate(bone.gameObject);
    }
}
