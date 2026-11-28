using NUnit.Framework;
using UnityEngine;

public class StandSummonTests
{
    GameObject go, ghost;
    StandSummon stand;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("user");
        stand = go.AddComponent<StandSummon>();
        ghost = new GameObject("ghost");
        ghost.SetActive(false);
        stand.standModel = ghost.transform;
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(ghost);
    }

    [TestCase(FighterState.Idle, true)]
    [TestCase(FighterState.Walk, true)]
    [TestCase(FighterState.Air, true)]
    [TestCase(FighterState.Block, true)]
    [TestCase(FighterState.Attack, false)]
    [TestCase(FighterState.HitStun, false)]
    [TestCase(FighterState.Dead, false)]
    public void StandCanOnlyBeToggledWhenTheUserIsFreeToAct(FighterState state, bool expected)
    {
        Assert.AreEqual(expected, StandSummon.CanToggle(state));
    }

    [Test]
    public void TogglingSummonsThenDismisses()
    {
        Assert.IsTrue(stand.TryToggle(FighterState.Idle));
        Assert.IsTrue(stand.IsOut);
        Assert.IsTrue(ghost.activeSelf);

        Assert.IsTrue(stand.TryToggle(FighterState.Idle));
        Assert.IsFalse(stand.IsOut);
    }

    [Test]
    public void StandCannotBeSummonedDuringHitStun()
    {
        Assert.IsFalse(stand.TryToggle(FighterState.HitStun));
        Assert.IsFalse(stand.IsOut);
        Assert.IsFalse(ghost.activeSelf);
    }

    [Test]
    public void AppearAmountMovesTowardItsGoalWithoutOvershooting()
    {
        Assert.AreEqual(0.5f, StandSummon.NextAppear(0f, true, 0.1f, 0.2f), 0.001f);
        Assert.AreEqual(1f, StandSummon.NextAppear(0.9f, true, 0.1f, 0.2f), 0.001f);
        Assert.AreEqual(0f, StandSummon.NextAppear(0.1f, false, 0.1f, 0.2f), 0.001f);
    }
}
