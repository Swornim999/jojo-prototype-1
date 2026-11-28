using System;
using System.Linq;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
#endif

public class FighterAnimationTests
{
    [TestCase(FighterState.Idle, AttackKind.None, "Idle")]
    [TestCase(FighterState.Walk, AttackKind.None, "Walk")]
    [TestCase(FighterState.Air, AttackKind.None, "Jump")]
    [TestCase(FighterState.Attack, AttackKind.Light, "Punch")]
    [TestCase(FighterState.Attack, AttackKind.Heavy, "Heavy")]
    [TestCase(FighterState.Attack, AttackKind.Ult, "Ult")]
    [TestCase(FighterState.Block, AttackKind.None, "Block")]
    [TestCase(FighterState.HitStun, AttackKind.None, "Hit")]
    [TestCase(FighterState.Dead, AttackKind.None, "Death")]
    // CurrentAttack keeps its old value after an attack, so it must not affect other states
    [TestCase(FighterState.Idle, AttackKind.Heavy, "Idle")]
    public void StateNameMatchesFighterState(FighterState state, AttackKind attack, string expected)
    {
        Assert.AreEqual(expected, FighterAnimator.StateNameFor(state, attack));
    }

    [Test]
    public void WalkingAwayFromTheOpponentPlaysWalkBack()
    {
        Assert.AreEqual("WalkBack", FighterAnimator.StateNameFor(FighterState.Walk, AttackKind.None, true));
        Assert.AreEqual("Idle", FighterAnimator.StateNameFor(FighterState.Idle, AttackKind.None, true));
    }

    [TestCase("Punch")]
    [TestCase("Heavy")]
    [TestCase("Ult")]
    [TestCase("Hit")]
    public void CombatStatesBlendFasterThanTheQuickestStartUp(string state)
    {
        Assert.Less(FighterAnimator.BlendFor(state), new AttackStats().startup);
    }

    [TestCase("Idle")]
    [TestCase("Walk")]
    [TestCase("WalkBack")]
    public void MovementBlendsAreSofterThanAttackBlends(string state)
    {
        Assert.Greater(FighterAnimator.BlendFor(state), FighterAnimator.BlendFor("Punch"));
    }

#if UNITY_EDITOR // AssetDatabase only exists inside the Unity Editor
    const string ControllerPath = "Assets/Mixamo/FighterAnimation.controller";

    static ChildAnimatorState[] ControllerStates()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.IsNotNull(controller, "No controller at " + ControllerPath);
        return controller.layers[0].stateMachine.states;
    }

    // At the moment the hitbox switches on, a hand or foot must be reaching toward the opponent
    [TestCase("Punch")]
    [TestCase("Heavy")]
    [TestCase("Ult")]
    public void AttackStrikesForwardWhenTheHitboxSwitchesOn(string stateName)
    {
        var attackState = ControllerStates().First(s => s.state.name == stateName).state;
        var clip = (AnimationClip)attackState.motion;
        // for the barrage, a quarter of the way through its loop, when one arm is fully out
        float startup = stateName == "Punch" ? 0.10f : stateName == "Heavy" ? 0.30f : 0.07f;

        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mixamo/X Bot.fbx");
        var copy = UnityEngine.Object.Instantiate(model, Vector3.zero, Quaternion.identity); // faces +Z
        var animator = copy.GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // nothing renders it in a test
        var graph = UnityEngine.Playables.PlayableGraph.Create("pose");
        var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator);
        var playable = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(false);
        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, playable);
        // a little into the active window, where the limb is out
        UnityEngine.Playables.PlayableExtensions.SetTime(playable, (startup + 0.03f) * attackState.speed);
        graph.Evaluate(0f);

        float hips = animator.GetBoneTransform(HumanBodyBones.Hips).position.z;
        var limbs = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        float forward = limbs.Max(b => animator.GetBoneTransform(b).position.z - hips);
        float backward = limbs.Max(b => hips - animator.GetBoneTransform(b).position.z);
        graph.Destroy();
        UnityEngine.Object.DestroyImmediate(copy);

        Assert.Greater(forward, 0.3f, "nothing reaches forward");
        Assert.Greater(forward, backward, "the strike points backwards");
    }

    [Test]
    public void ControllerHasEveryStateTheScriptPlays()
    {
        var existing = ControllerStates().Select(s => s.state.name).ToArray();

        var missing =
            (from FighterState state in Enum.GetValues(typeof(FighterState))
             from AttackKind attack in Enum.GetValues(typeof(AttackKind))
             select FighterAnimator.StateNameFor(state, attack))
            .Append("WalkBack")
            .Distinct()
            .Where(name => !existing.Contains(name))
            .ToArray();

        Assert.IsEmpty(missing, "Missing states: " + string.Join(", ", missing));
    }

    [Test]
    public void EveryControllerStateHasAHumanoidClip()
    {
        var bad = ControllerStates()
            .Where(s => !(s.state.motion is AnimationClip clip && clip.isHumanMotion))
            .Select(s => "'" + s.state.name + "'")
            .ToArray();

        Assert.IsEmpty(bad, "States with no clip or a non-Humanoid clip: " + string.Join(", ", bad));
    }
#endif
}
