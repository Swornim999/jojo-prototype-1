using NUnit.Framework;
using UnityEngine;

public class StunTests
{
    GameObject go, ghost;
    Fighter fighter;
    StandSummon stand;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("victim");
        ghost = new GameObject("ghost");
        stand = go.AddComponent<StandSummon>(); // before Fighter, so Fighter finds it
        stand.standModel = ghost.transform;
        go.AddComponent<DummyAIInput>();
        fighter = go.AddComponent<Fighter>();
        fighter.hitStopTime = 0f; // do not freeze time inside a test
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(ghost);
    }

    void Hit(bool heavyBlow = true) =>
        fighter.TakeHit(10, go.transform.position + Vector3.right, 0f, heavyBlow);

    [Test]
    public void StunLastsOnePointEightSeconds()
    {
        Assert.AreEqual(1.8f, fighter.stunTime, 0.001f);
    }

    [Test]
    public void ANormalOrUltimateBlowNeverStuns()
    {
        stand.TryToggle(FighterState.Idle);
        Hit(heavyBlow: false);
        Assert.IsFalse(fighter.IsStunned);
    }

    [Test]
    public void AHitWhileTheStandIsOutStunsTheUser()
    {
        stand.TryToggle(FighterState.Idle);
        Hit();
        Assert.IsTrue(fighter.IsStunned);
        Assert.AreEqual(Time.time + 1.8f, fighter.StunEndsAt, 0.01f);
    }

    [Test]
    public void AHitWithoutAStandOnlyFlinches()
    {
        Hit();
        Assert.IsFalse(fighter.IsStunned);
        Assert.AreEqual(FighterState.HitStun, fighter.State);
    }

    [Test]
    public void MoreHitsDoNotMakeTheStunLonger()
    {
        stand.TryToggle(FighterState.Idle);
        Hit();
        float end = fighter.StunEndsAt;
        Hit();
        Assert.AreEqual(end, fighter.StunEndsAt);
    }

    // Without a short protection afterwards, a fighter could be stunned for ever
    [TestCase(10f, 13f, false)] // still stunned
    [TestCase(13.5f, 13f, false)] // just recovered
    [TestCase(15.1f, 13f, true)] // protection over
    public void ANewStunWaitsUntilTheProtectionIsOver(float now, float lastStunEnd, bool expected)
    {
        Assert.AreEqual(expected, Fighter.CanStartStun(now, lastStunEnd, 2f));
    }

    [Test]
    public void AStunnedFighterHasItsOwnAnimationAndCannotCallTheStandBack()
    {
        Assert.AreEqual("Stunned", FighterAnimator.StateNameFor(FighterState.Stunned, AttackKind.None));
        Assert.AreEqual("Stunned", StandSummon.UserAnimationFor(FighterState.Stunned, true, 1f, "Stunned"));
        // the Stand has its own pose: leaning and looking down, without a hand on its head
        Assert.AreEqual("StunnedStand", StandSummon.StandAnimationFor("Stunned"));
        Assert.IsFalse(StandSummon.CanToggle(FighterState.Stunned));
    }
}
