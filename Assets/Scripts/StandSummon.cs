using System;
using UnityEngine;

// Calls the Stand out and sends it away again. Put this on the fighter (next to Fighter).
// While it is out, the Stand takes the fighting spot and performs the attacks, and the user's
// own model steps back behind it. The user still takes the damage.
public class StandSummon : MonoBehaviour
{
    public Transform standModel;      // the see-through model (a child of the fighter)
    public float appearTime = 0.25f;  // seconds to rise out of the user, or to sink back
    public Vector3 floatOffset = new Vector3(0f, -1f, 0f); // from the fighting spot down to the floor
    public float size = 1.1f;         // slightly bigger than the user
    public float hoverHeight = 0.4f;  // how high it floats
    public float bobHeight = 0.15f;   // how far it moves up and down around that height
    public float bobPerSecond = 0.6f;

    [Header("The user steps back")]
    public Transform userModel;       // the user's own model, which retreats while the Stand fights
    public float retreatDistance = 1.7f;
    public float stepTime = 0.65f;    // seconds for the two steps, in either direction
    public float attackSpeed = 1.6f;  // how much faster the Stand attacks

    [Header("Summon pose")]
    public string summonPose = "PosePoint"; // the state the user strikes after stepping back
    public float poseTime = 2f;

    public bool IsOut { get; private set; }

    // How far behind the fighting spot the user is standing right now, in units
    public float Retreat => retreat * retreatDistance;

    public bool IsStepping => userModel != null && (IsOut ? retreat < 1f : retreat > 0f);

    // Fighter multiplies its attack timings by this (smaller = quicker)
    public float AttackTimeScale => IsOut ? 1f / attackSpeed : 1f;

    // Tells listeners when the Stand is called (true) or sent away (false)
    public event Action<bool> Toggled;

    float appear; // 0 = hidden inside the user, 1 = fully out
    float flash;  // the bright burst at the moment of summoning
    float retreat;     // 0 = user at the fighting spot, 1 = all the way back
    float standingY;   // the body's height when standing, used to keep the retreated user on the floor
    Animator standAnimator;
    float poseLeft;     // seconds of the summon pose still to show
    bool posed;         // has this summon's pose started?
    Fighter fighter;
    Renderer[] renderers;
    MaterialPropertyBlock block;

    void Awake()
    {
        fighter = GetComponent<Fighter>();
        standingY = transform.position.y;
    }

    // A Stand can only be called or dismissed when its user is free to act
    public static bool CanToggle(FighterState state) =>
        state != FighterState.Attack && state != FighterState.HitStun && state != FighterState.Stunned
        && state != FighterState.Dead;

    public bool TryToggle(FighterState state)
    {
        if (standModel == null || IsStepping || !CanToggle(state)) return false;
        SetOut(!IsOut);
        return true;
    }

    void SetOut(bool value)
    {
        IsOut = value;
        posed = false;
        poseLeft = 0f;
        if (value)
        {
            flash = 1f;
            Place(); // position it before it is first drawn
            standModel.gameObject.SetActive(true);
        }
        Toggled?.Invoke(value);
    }

    public static float NextAppear(float current, bool isOut, float delta, float duration) =>
        Mathf.MoveTowards(current, isOut ? 1f : 0f, delta / duration);

    // What the user's own model should play. "mirrored" is what the Stand is playing.
    public static string UserAnimationFor(FighterState state, bool isOut, float retreat, string mirrored)
    {
        // The user feels whatever hurts the Stand
        if (state == FighterState.Dead || state == FighterState.HitStun || state == FighterState.Stunned) return mirrored;
        if (isOut && retreat < 1f) return "StepBack";
        if (!isOut && retreat > 0f) return "StepForward";
        if (!isOut) return mirrored;
        // Standing back: follow the movement, but leave the fighting to the Stand
        return state == FighterState.Walk ? mirrored : "Idle";
    }

    // The same question, answered for this Stand right now
    public string UserAnimation(FighterState state, string mirrored) =>
        PoseOr(UserAnimationFor(state, IsOut, retreat, mirrored), poseLeft, summonPose);

    // The pose takes the place of standing and walking only: getting hurt still shows
    public static string PoseOr(string normal, float poseLeft, string pose)
    {
        bool calm = normal == "Idle" || normal == "Walk" || normal == "WalkBack";
        return calm && poseLeft > 0f ? pose : normal;
    }

    // Starts the pose once the steps back are finished, then counts it down
    void UpdatePose()
    {
        if (!IsOut || retreat < 1f) return;
        if (!posed)
        {
            posed = true;
            poseLeft = poseTime;
        }
        else poseLeft = Mathf.Max(0f, poseLeft - Time.deltaTime);
    }

    void MoveUser()
    {
        if (userModel == null) return;

        // A defeated user falls where they stand instead of walking back
        if (fighter == null || fighter.State != FighterState.Dead)
            retreat = Mathf.MoveTowards(retreat, IsOut ? 1f : 0f, Time.deltaTime / stepTime);

        // The body (the Stand's spot) can jump; a user standing back stays on the floor
        float lift = Mathf.Max(0f, transform.position.y - standingY) * retreat;
        userModel.localPosition = new Vector3(-Retreat, -1f - lift, 0f);
    }

    // LateUpdate, so the Stand follows after the user has moved this frame
    void LateUpdate()
    {
        if (standModel == null) return;
        if (IsOut && fighter != null && fighter.State == FighterState.Dead) SetOut(false);

        MoveUser();
        UpdatePose();

        // It appears quickly, but fades slowly while the user walks forward again
        appear = NextAppear(appear, IsOut, Time.deltaTime, IsOut || userModel == null ? appearTime : stepTime);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);

        if (!IsOut && appear <= 0f)
        {
            if (standModel.gameObject.activeSelf) standModel.gameObject.SetActive(false);
            return;
        }
        Place();
        Tint();
        MatchAttackSpeed();
    }

    // Height of the Stand's feet: a wave around the hover height. It floats whatever it is doing.
    public static float HeightAboveFloor(float time, float hover, float bob, float perSecond) =>
        hover + Mathf.Sin(time * perSecond * Mathf.PI * 2f) * bob;

    // A floating Stand glides instead of walking or jumping, and has its own dazed pose
    public static string StandAnimationFor(string userState)
    {
        if (userState == "Walk" || userState == "WalkBack" || userState == "Jump") return "Idle";
        return userState == "Stunned" ? "StunnedStand" : userState;
    }

    // The attack timings are shorter while the Stand is out, so its clips must play faster to match
    void MatchAttackSpeed()
    {
        if (standAnimator == null) standAnimator = standModel.GetComponent<Animator>();
        if (standAnimator == null) return;
        // Only the normal punch is shortened. The combo and the ultimate have fixed lengths.
        bool attacking = fighter != null && fighter.State == FighterState.Attack
                         && fighter.CurrentAttack == AttackKind.Light;
        standAnimator.speed = attacking ? attackSpeed : 1f;
    }

    void Place()
    {
        float eased = Mathf.SmoothStep(0f, 1f, appear);
        float height = HeightAboveFloor(Time.time, hoverHeight, bobHeight, bobPerSecond);

        // transform.right is the way the user faces
        Vector3 spot = transform.right * floatOffset.x + Vector3.up * (floatOffset.y + height)
                       + Vector3.forward * floatOffset.z;
        Vector3 inside = transform.right * -Retreat + Vector3.down; // starts at the user's feet and flies forward

        standModel.position = transform.position + Vector3.Lerp(inside, spot, eased);
        standModel.rotation = transform.rotation * Quaternion.Euler(0f, 90f, 0f);
        standModel.localScale = Vector3.one * size * Mathf.Lerp(0.7f, 1f, eased);
    }

    // Fades the Stand in and out without changing the shared material
    void Tint()
    {
        if (renderers == null) renderers = standModel.GetComponentsInChildren<Renderer>(true);
        if (block == null) block = new MaterialPropertyBlock();

        foreach (var r in renderers)
        {
            if (r is TrailRenderer) continue;
            r.GetPropertyBlock(block);
            block.SetFloat("_Alpha", appear);
            block.SetFloat("_Flash", flash);
            r.SetPropertyBlock(block);
        }
    }
}
