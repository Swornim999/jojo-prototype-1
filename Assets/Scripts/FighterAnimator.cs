using UnityEngine;

// Plays the right animation for whatever state the Fighter is in.
// Put this on the character model (the child object that has the Animator),
// then drag the Player (or Enemy) into the Fighter slot.
//
// The Animator Controller needs states named exactly:
// Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death
// Player and Enemy share one controller; each model has its own Animator, so they play separately.
[RequireComponent(typeof(Animator))]
public class FighterAnimator : MonoBehaviour
{
    public Fighter fighter;         // the fighter whose state we copy

    Animator animator;
    Rigidbody body;  // the fighter's body, used to tell forward walking from backing away
    string current;  // the state we last asked for (null, so the first frame always plays something)
    int seenHits;    // how many hits we have already reacted to
    StandSummon ownStand; // set only on a user's own model, which steps back when the Stand is out
    bool isStandModel;    // set only on the Stand itself, which floats instead of walking

    public string Current => current; // the state being played (FighterFlair reads this)

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (fighter != null) body = fighter.GetComponent<Rigidbody>();
    }

    void Start()
    {
        if (fighter == null) return;
        var stand = fighter.GetComponent<StandSummon>();
        if (stand == null) return;
        if (stand.userModel == transform) ownStand = stand;
        isStandModel = stand.standModel == transform;
    }

    // A model that was switched off (the Stand) must pick up the current state again
    void OnEnable()
    {
        current = null;
        if (fighter != null) seenHits = fighter.HitCount;
    }

    // LateUpdate runs after the Fighter has decided its state this frame.
    void LateUpdate()
    {
        if (fighter == null) return; // story scenes leave this empty and call PlayState instead

        // transform.right is the way the fighter faces, so moving against it means backing away
        bool walkingBack = body != null && body.linearVelocity.x * fighter.transform.right.x < -0.1f;
        string next = StateNameFor(fighter.State, fighter.CurrentAttack, walkingBack);
        if (ownStand != null) next = ownStand.UserAnimation(fighter.State, next);
        if (isStandModel) next = StandSummon.StandAnimationFor(next);

        // A second hit during hit stun keeps the same state, so the hit counter restarts the flinch
        bool newHit = fighter.HitCount != seenHits;
        seenHits = fighter.HitCount;

        if (next == current && !(newHit && next == "Hit")) return;

        PlayState(next);
    }

    // The one place that turns a fighter state into an Animator state name (unit tested).
    public static string StateNameFor(FighterState state, AttackKind attack, bool walkingBack = false)
    {
        switch (state)
        {
            case FighterState.Walk:    return walkingBack ? "WalkBack" : "Walk";
            case FighterState.Air:     return "Jump";
            case FighterState.Block:   return "Block";
            case FighterState.HitStun: return "Hit";
            case FighterState.Dead:    return "Death";
            case FighterState.Stunned: return "Stunned";
            case FighterState.Attack:
                if (attack == AttackKind.Heavy) return "Heavy";
                if (attack == AttackKind.Ult) return "Ult";
                return "Punch";
            default:                   return "Idle";
        }
    }

    // How long to blend INTO a state. Combat must snap; movement should flow.
    public static float BlendFor(string stateName)
    {
        switch (stateName)
        {
            case "Hit":   return 0.03f;
            case "Punch":
            case "Heavy":
            case "Ult":   return 0.06f;
            case "PosePoint":
            case "PoseEmbrace": return 0.1f; // snappy, so the pose reads at once
            case "Block":
            case "Jump":
            case "Death": return 0.08f;
            default:      return 0.18f; // Idle, Walk, WalkBack
        }
    }

    // Other scripts (cutscenes, puzzle screen) can play any state by name.
    public void PlayState(string stateName)
    {
        current = stateName;
        // The last 0 restarts the clip from its first frame, even if it is still fading out
        animator.CrossFadeInFixedTime(stateName, BlendFor(stateName), 0, 0f);
    }
}
