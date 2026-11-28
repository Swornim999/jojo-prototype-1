using NUnit.Framework;

public class StandFloatTests
{
    // The height does not depend on what the Stand is doing, so it floats while attacking too
    [Test]
    public void AStandNeverTouchesTheFloor()
    {
        for (float time = 0f; time < 4f; time += 0.05f)
            Assert.Greater(StandSummon.HeightAboveFloor(time, 0.4f, 0.15f, 0.6f), 0.2f);
    }

    [Test]
    public void AStandMovesUpAndDown()
    {
        float high = StandSummon.HeightAboveFloor(0.25f, 0.4f, 0.15f, 1f); // top of the wave
        float low = StandSummon.HeightAboveFloor(0.75f, 0.4f, 0.15f, 1f);  // bottom of the wave
        Assert.AreEqual(0.3f, high - low, 0.001f);
    }

    // A floating Stand glides, so it does not move its legs as if walking
    [TestCase("Walk", "Idle")]
    [TestCase("WalkBack", "Idle")]
    [TestCase("Jump", "Idle")]
    [TestCase("Punch", "Punch")]
    [TestCase("Hit", "Hit")]
    public void StandGlidesInsteadOfWalking(string userState, string expected)
    {
        Assert.AreEqual(expected, StandSummon.StandAnimationFor(userState));
    }
}
