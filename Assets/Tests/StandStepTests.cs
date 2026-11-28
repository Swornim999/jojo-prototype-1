using NUnit.Framework;
using UnityEngine;

public class StandStepTests
{
    GameObject go, ghost, model;
    StandSummon stand;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("user");
        stand = go.AddComponent<StandSummon>();
        ghost = new GameObject("ghost");
        model = new GameObject("model");
        model.transform.SetParent(go.transform);
        stand.standModel = ghost.transform;
        stand.userModel = model.transform;
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(ghost);
    }

    [Test]
    public void StandCannotBeCalledBackWhileTheUserIsStillSteppingBack()
    {
        Assert.IsTrue(stand.TryToggle(FighterState.Idle));
        Assert.IsTrue(stand.IsStepping);
        Assert.IsFalse(stand.TryToggle(FighterState.Idle));
        Assert.IsTrue(stand.IsOut);
    }

    [Test]
    public void AttacksAreFasterOnlyWhileTheStandIsOut()
    {
        Assert.AreEqual(1f, stand.AttackTimeScale);
        stand.TryToggle(FighterState.Idle);
        Assert.Less(stand.AttackTimeScale, 1f);
    }

    // user state, is the Stand out, how far back (0 to 1), what the Stand mirrors, expected
    [TestCase(FighterState.Idle, true, 0.3f, "Idle", "StepBack")]
    [TestCase(FighterState.Attack, true, 0.3f, "Punch", "StepBack")]
    [TestCase(FighterState.Idle, false, 0.6f, "Idle", "StepForward")]
    [TestCase(FighterState.Attack, true, 1f, "Heavy", "Idle")]
    [TestCase(FighterState.Block, true, 1f, "Block", "Idle")]
    [TestCase(FighterState.Walk, true, 1f, "WalkBack", "WalkBack")]
    [TestCase(FighterState.HitStun, true, 1f, "Hit", "Hit")]
    [TestCase(FighterState.Dead, false, 1f, "Death", "Death")]
    [TestCase(FighterState.Attack, false, 0f, "Heavy", "Heavy")]
    public void UserAnimationDependsOnTheStand(FighterState state, bool isOut, float retreat, string mirrored, string expected)
    {
        Assert.AreEqual(expected, StandSummon.UserAnimationFor(state, isOut, retreat, mirrored));
    }
}
