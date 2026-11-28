using NUnit.Framework;

public class ImpactEffectTests
{
    [Test]
    public void BiggerHitsShakeTheCameraMore()
    {
        Assert.Greater(FightCamera.ShakeFor(0.5f), FightCamera.ShakeFor(0.1f));
    }

    [Test]
    public void ShakeIsCappedAndHealingDoesNotShake()
    {
        Assert.LessOrEqual(FightCamera.ShakeFor(1f), 0.4f);
        Assert.AreEqual(0f, FightCamera.ShakeFor(-0.3f));
    }

    [Test]
    public void MenaceLettersFadeInThenOut()
    {
        Assert.AreEqual(0f, MenaceEffect.AlphaAt(0f), 0.001f);
        Assert.AreEqual(1f, MenaceEffect.AlphaAt(0.4f), 0.001f);
        Assert.AreEqual(0f, MenaceEffect.AlphaAt(1f), 0.001f);
    }
}
