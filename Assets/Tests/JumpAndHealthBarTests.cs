using NUnit.Framework;
using UnityEngine;

public class JumpAndHealthBarTests
{
    [Test]
    public void JumpSpeedReachesExactlyTheRequestedHeight()
    {
        float speed = Fighter.JumpSpeedFor(1.2f, 20f);
        Assert.AreEqual(1.2f, speed * speed / (2f * 20f), 0.001f);
    }

    [Test]
    public void DefaultJumpIsLowerThanTheFighterAndShort()
    {
        var go = new GameObject("jumper");
        go.AddComponent<DummyAIInput>(); // Fighter reports an error without an input component
        var fighter = go.AddComponent<Fighter>();
        float gravity = 9.81f * fighter.gravityScale;
        float airTime = 2f * Fighter.JumpSpeedFor(fighter.jumpHeight, gravity) / gravity;

        Assert.Less(fighter.jumpHeight, 2f); // the fighter is 2 units tall
        Assert.Less(airTime, 0.8f);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void DamageChipWaitsBeforeItDrains()
    {
        Assert.AreEqual(1f, HealthBarUI.NextChip(1f, 0.5f, 0.2f, 0.1f, 1f));
    }

    [Test]
    public void DamageChipDrainsTowardHealthAndStopsThere()
    {
        Assert.AreEqual(0.9f, HealthBarUI.NextChip(1f, 0.5f, 0f, 0.1f, 1f), 0.001f);
        Assert.AreEqual(0.5f, HealthBarUI.NextChip(0.55f, 0.5f, 0f, 0.1f, 1f), 0.001f);
    }

    [Test]
    public void DamageChipJumpsUpAtOnceWhenHealthIsRestored()
    {
        Assert.AreEqual(1f, HealthBarUI.NextChip(0.2f, 1f, 0.5f, 0.1f, 1f));
    }

    [Test]
    public void BarTurnsRedWhenHealthIsLow()
    {
        Color low = HealthBarUI.ColourFor(0.1f, Color.green, Color.yellow, Color.red);
        Color full = HealthBarUI.ColourFor(1f, Color.green, Color.yellow, Color.red);
        Assert.AreEqual(Color.red, low);
        Assert.AreEqual(Color.green, full);
    }
}
