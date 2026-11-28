using NUnit.Framework;
using UnityEngine;

public class HeavyAttackTests
{
    GameObject go;
    Fighter fighter;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("attacker");
        go.AddComponent<DummyAIInput>();
        fighter = go.AddComponent<Fighter>();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    void Lights(int count)
    {
        for (int i = 0; i < count; i++) Assert.IsTrue(fighter.TryUseAttack(AttackKind.Light));
    }

    [Test]
    public void HeavyIsLockedAtTheStart()
    {
        Assert.IsFalse(fighter.HeavyReady);
        Assert.IsFalse(fighter.TryUseAttack(AttackKind.Heavy));
    }

    [Test]
    public void TwoNormalAttacksAreNotEnough()
    {
        Lights(2);
        Assert.IsFalse(fighter.TryUseAttack(AttackKind.Heavy));
    }

    [Test]
    public void ThreeNormalAttacksUnlockOneHeavy()
    {
        Lights(3);
        Assert.IsTrue(fighter.TryUseAttack(AttackKind.Heavy));
        Assert.IsFalse(fighter.TryUseAttack(AttackKind.Heavy)); // used up: earn it again
        Assert.AreEqual(0, fighter.HeavyCharge);
    }

    [Test]
    public void ExtraNormalAttacksDoNotSaveUpASecondHeavy()
    {
        Lights(7);
        Assert.AreEqual(3, fighter.HeavyCharge);
    }

    [Test]
    public void TheUltimateNeitherChargesNorUsesTheHeavy()
    {
        Lights(2);
        fighter.TryUseAttack(AttackKind.Ult);
        Assert.AreEqual(2, fighter.HeavyCharge);
    }
}
