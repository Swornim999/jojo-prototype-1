using UnityEngine;

// Plays the right animation for whatever state the Fighter is in.
// Put this on the character model (the child object that has the Animator),
// then drag the Player (or Enemy) into the Fighter slot.
//
// The Animator Controller needs states named exactly:
// Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death
// plus any extra states you add (StandProj, StandRush, Crouch, Dash, ...).
//
// Optionally assign an AnimationData asset to drive per-character clips
// without changing code. When a clip is assigned in AnimationData it is
// cross-faded directly; otherwise the state name is used as before.
public class FighterAnimator : MonoBehaviour
{
    public Fighter fighter;        // the fighter whose state we copy
    public float blendTime = 0.1f; // seconds to blend from one animation to the next
    public AnimationData animationData; // optional per-character clip config

    Animator animator;
    FighterState lastState = (FighterState)(-1); // "nothing yet", so the first frame always plays something
    AttackKind lastAttack = AttackKind.None;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // LateUpdate runs after the Fighter has decided its state this frame.
    void LateUpdate()
    {
        if (fighter == null || animator == null) return;

        // Only change the animation when the state (or the attack) changes
        if (fighter.State == lastState && fighter.CurrentAttack == lastAttack) return;
        lastState = fighter.State;
        lastAttack = fighter.CurrentAttack;

        var clip = ClipFor(fighter.State, fighter.CurrentAttack);
        if (clip.clip != null)
        {
            animator.CrossFadeInFixedTime(clip.name, blendTime);
            if (animationData != null && animationData.globalSpeed > 0f)
                animator.speed = animationData.globalSpeed;
            else
                animator.speed = 1f;
        }
        else
        {
            animator.CrossFadeInFixedTime(clip.name, blendTime);
            animator.speed = 1f;
        }
    }

    // Returns the clip (from AnimationData if assigned) and the Animator state name to cross-fade to.
    (AnimationClip clip, string name) ClipFor(FighterState state, AttackKind attack)
    {
        string name;
        switch (state)
        {
            case FighterState.Walk:    name = "Walk";    break;
            case FighterState.Air:     name = "Jump";    break;
            case FighterState.Block:   name = "Block";   break;
            case FighterState.HitStun: name = "Hit";     break;
            case FighterState.Dead:    name = "Death";   break;
            case FighterState.Attack:
                if (attack == AttackKind.Heavy) name = "Heavy";
                else if (attack == AttackKind.Ult) name = "Ult";
                else name = "Punch";
                break;
            default:                   name = "Idle";    break;
        }

        AnimationClip clip = null;
        if (animationData != null) clip = DataClipFor(name);
        return (clip, name);
    }

    AnimationClip DataClipFor(string name)
    {
        if (animationData == null) return null;
        return name switch
        {
            "Idle"    => animationData.idle,
            "Walk"    => animationData.walk,
            "Jump"    => animationData.jump,
            "Punch"   => animationData.punch,
            "Heavy"   => animationData.heavy,
            "Ult"     => animationData.ult,
            "Block"   => animationData.block,
            "Hit"     => animationData.hit,
            "Death"   => animationData.death,
            "Crouch"  => animationData.crouch,
            "Dash"    => animationData.dash,
            "Knockdown" => animationData.knockdown,
            "GetUp"   => animationData.getUp,
            "Win"     => animationData.win,
            "Lose"    => animationData.lose,
            "Taunt"   => animationData.taunt,
            "Intro"   => animationData.intro,
            "StandProj" => animationData.standProj,
            "StandRush" => animationData.standRush,
            "StandDash" => animationData.standDash,
            "StandStun" => animationData.standStun,
            _         => null,
        };
    }

    // Public helpers so other scripts (e.g. cutscenes, puzzle UI) can trigger
    // named animations directly by Animator state name.
    public void PlayState(string stateName) => animator?.CrossFadeInFixedTime(stateName, blendTime);
    public void PlayState(string stateName, float blend) => animator?.CrossFadeInFixedTime(stateName, blend);
}
