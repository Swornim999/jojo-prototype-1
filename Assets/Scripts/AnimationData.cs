using UnityEngine;

// Per-character animation clip configuration.
// One asset per character, assigned to FighterAnimator.
// Lets you swap which Mixamo clip plays for each state without code changes.
[CreateAssetMenu(menuName = "Jojolion/Animation Data")]
public class AnimationData : ScriptableObject
{
    [Header("Core combat")]
    public AnimationClip idle;
    public AnimationClip walk;
    public AnimationClip jump;
    public AnimationClip punch;
    public AnimationClip heavy;
    public AnimationClip ult;
    public AnimationClip block;
    public AnimationClip hit;
    public AnimationClip death;

    [Header("Extra combat")]
    public AnimationClip crouch;
    public AnimationClip dash;
    public AnimationClip knockdown;
    public AnimationClip getUp;
    public AnimationClip win;
    public AnimationClip lose;
    public AnimationClip taunt;
    public AnimationClip intro;

    [Header("Stand moves")]
    public AnimationClip standProj;
    public AnimationClip standRush;
    public AnimationClip standDash;
    public AnimationClip standStun;

    [Header("Story")]
    public AnimationClip talkIdle;
    public AnimationClip talkPoint;
    public AnimationClip talkPalm;
    public AnimationClip shock;
    public AnimationClip angry;
    public AnimationClip sad;
    public AnimationClip walkScene;
    public AnimationClip photo;
    public AnimationClip deathKneel;
    public AnimationClip pointForward;

    [Header("Puzzle / UI")]
    public AnimationClip roundWin;
    public AnimationClip roundLose;
    public AnimationClip puzzleIdle;
    public AnimationClip cardPick;
    public AnimationClip matchOk;
    public AnimationClip matchBad;

    // Speed multiplier applied to the Animator state (1 = normal).
    // Cheap way to differentiate characters on the same clip:
    // Jotaro Heavy 0.9x (slower, heavier), Kakyoin StandRush 1.2x (faster barrage).
    public float globalSpeed = 1f;
}
