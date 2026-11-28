using NUnit.Framework;
using UnityEngine;

public class UltimateTests
{
    GameObject go;
    Fighter victim;
    Health health;
    int defeats;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("victim");
        go.AddComponent<DummyAIInput>();
        victim = go.AddComponent<Fighter>();
        health = go.GetComponent<Health>();
        defeats = 0;
        victim.Defeated += _ => defeats++;
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    [Test]
    public void TheBarrageLastsSevenSeconds()
    {
        Assert.AreEqual(7f, victim.ultDuration);
    }

    [Test]
    public void TheUltimateNeedsFiveNormalAttacksAndThreeHeavyOnes()
    {
        // three heavy combos need nine normal attacks, which also covers the five
        for (int heavy = 0; heavy < 3; heavy++)
        {
            Assert.IsFalse(victim.UltReady);
            for (int i = 0; i < 3; i++) victim.TryUseAttack(AttackKind.Light);
            Assert.IsTrue(victim.TryUseAttack(AttackKind.Heavy));
        }
        Assert.IsTrue(victim.UltReady);
    }

    [Test]
    public void NormalAttacksAloneNeverUnlockTheUltimate()
    {
        for (int i = 0; i < 30; i++) victim.TryUseAttack(AttackKind.Light);
        Assert.IsFalse(victim.UltReady);
        Assert.IsFalse(victim.TryUseAttack(AttackKind.Ult));
    }

    [Test]
    public void UsingTheUltimateStartsTheCountAgain()
    {
        for (int heavy = 0; heavy < 3; heavy++)
        {
            for (int i = 0; i < 3; i++) victim.TryUseAttack(AttackKind.Light);
            victim.TryUseAttack(AttackKind.Heavy);
        }
        Assert.IsTrue(victim.TryUseAttack(AttackKind.Ult));
        Assert.AreEqual(0, victim.UltLights);
        Assert.AreEqual(0, victim.UltHeavies);
        Assert.IsFalse(victim.UltReady);
    }

    [Test]
    public void TheHeavyComboLastsThreeSecondsAndItsPunchesAddUpToTheHeavyDamage()
    {
        Assert.AreEqual(3f, victim.heavyComboTime);
        Assert.AreEqual(victim.heavy.damage, victim.comboJabs * victim.comboJabDamage + victim.FinisherDamage);
        // the heavy blow still has time to finish inside the three seconds
        float blowEnds = victim.heavy.startup + victim.comboJabs * victim.comboInterval + 0.1f + victim.heavy.active;
        Assert.Less(blowEnds, victim.heavyComboTime);
    }

    [Test]
    public void EnoughHealthIsLeftToReachTheUltimate()
    {
        int damageBeforeUlt = 9 * victim.light.damage + 3 * victim.heavy.damage;
        Assert.Less(damageBeforeUlt, health.maxHealth);
    }

    [Test]
    public void AKnockedOutFighterKeepsTakingPunchesUntilTheBarrageEnds()
    {
        victim.BeginPummel();
        for (int i = 0; i < 5; i++) victim.TakeBarrageHit(health.maxHealth);

        Assert.AreEqual(0, health.Current);
        Assert.AreEqual(5, victim.HitCount);                    // every punch still made it flinch
        Assert.AreEqual(FighterState.HitStun, victim.State);    // still on their feet
        Assert.AreEqual(0, defeats);                            // the match is not over yet
    }

    [Test]
    public void TheKnockoutHappensOnceWhenTheBarrageEnds()
    {
        victim.BeginPummel();
        victim.TakeBarrageHit(health.maxHealth);
        victim.EndPummel();
        victim.EndPummel();

        Assert.AreEqual(FighterState.Dead, victim.State);
        Assert.AreEqual(1, defeats);
    }

    [Test]
    public void AFighterWhoSurvivesIsFreeAgain()
    {
        victim.BeginPummel();
        victim.TakeBarrageHit(1);
        victim.EndPummel();

        Assert.AreEqual(FighterState.Idle, victim.State);
        Assert.IsFalse(victim.IsPummeled);
        Assert.AreEqual(0, defeats);
    }

    [Test]
    public void OtherHitsAreIgnoredDuringTheBarrage()
    {
        victim.BeginPummel();
        victim.TakeHit(30, go.transform.position + Vector3.right, 5f, true);
        Assert.AreEqual(health.maxHealth, health.Current);
    }
}
