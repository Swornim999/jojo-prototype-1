using System.Collections.Generic;
using UnityEngine;

// Adds showy style on top of whatever clip is playing: a dramatic torso lean and twist for each state,
// a swagger while walking, and coloured trails on the hands during attacks.
// Put this on the character model, next to FighterAnimator.
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(FighterAnimator))]
public class FighterFlair : MonoBehaviour
{
    // Angles in degrees. lean: + forward, - arched back. twist: turns the torso.
    // tilt: leans sideways. chin: + lifts the chin.
    public struct Pose
    {
        public float lean, twist, tilt, chin;

        public Pose(float lean, float twist, float tilt, float chin)
        {
            this.lean = lean; this.twist = twist; this.tilt = tilt; this.chin = chin;
        }

        public static Pose None => new Pose(0f, 0f, 0f, 0f);

        public static Pose Lerp(Pose a, Pose b, float t) => new Pose(
            Mathf.Lerp(a.lean, b.lean, t), Mathf.Lerp(a.twist, b.twist, t),
            Mathf.Lerp(a.tilt, b.tilt, t), Mathf.Lerp(a.chin, b.chin, t));
    }

    // Turns one bone on top of the animation without the turn ever piling up.
    public class BoneOffset
    {
        readonly Transform bone;
        Quaternion clean, written;
        bool hasWritten;

        public BoneOffset(Transform bone) { this.bone = bone; }

        public void Apply(Quaternion worldTurn)
        {
            // If the bone still holds our last result, the Animator did not rewrite it: undo ours first
            if (hasWritten && bone.localRotation == written) bone.localRotation = clean;
            clean = bone.localRotation;
            bone.rotation = worldTurn * bone.rotation;
            written = bone.localRotation;
            hasWritten = true;
        }
    }

    public Material trailMaterial;                      // leave empty for no trails
    public Color aura = new Color(0.55f, 0.3f, 1f);     // trail colour for this character
    [Range(0f, 2f)] public float strength = 1f;         // 0 = plain clips
    public float swaggerDegrees = 12f;                  // shoulder swing while walking
    public float swaggerPerSecond = 1f;

    FighterAnimator driver;
    BoneOffset spine, chest, head;
    readonly List<TrailRenderer> trails = new List<TrailRenderer>();
    Pose current = Pose.None;

    public static Pose PoseFor(string stateName)
    {
        switch (stateName)
        {
            case "Idle":     return new Pose(-10f, 18f, -7f, 10f);
            case "Walk":     return new Pose(-8f, 8f, 5f, 8f);
            case "WalkBack": return new Pose(-13f, 15f, -5f, 10f);
            case "Jump":     return new Pose(-15f, 10f, 0f, 6f);
            case "Block":    return new Pose(7f, 10f, 0f, -4f);
            case "Punch":    return new Pose(9f, -12f, 0f, 0f);
            case "Heavy":    return new Pose(8f, -6f, 0f, 0f); // light: the combo clip does the twisting
            case "Ult":      return new Pose(10f, -8f, 0f, 4f); // light: the barrage clip does the twisting
            default:         return Pose.None; // Hit and Death stay exactly as animated
        }
    }

    void Start()
    {
        var animator = GetComponent<Animator>();
        driver = GetComponent<FighterAnimator>();

        spine = Offset(animator, HumanBodyBones.Spine);
        chest = Offset(animator, HumanBodyBones.Chest);
        head = Offset(animator, HumanBodyBones.Head);

        if (trailMaterial == null) return;
        AddTrail(animator, HumanBodyBones.LeftHand);
        AddTrail(animator, HumanBodyBones.RightHand); // all attacks use the hands
    }

    static BoneOffset Offset(Animator animator, HumanBodyBones id)
    {
        Transform bone = animator.GetBoneTransform(id);
        return bone != null ? new BoneOffset(bone) : null;
    }

    void AddTrail(Animator animator, HumanBodyBones id)
    {
        Transform bone = animator.GetBoneTransform(id);
        if (bone == null) return;

        var go = new GameObject("Trail");
        go.transform.SetParent(bone, false);
        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = 0.12f;
        trail.startWidth = 0.14f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.02f;
        trail.startColor = new Color(aura.r, aura.g, aura.b, 0.75f);
        trail.endColor = new Color(aura.r, aura.g, aura.b, 0f);
        trail.emitting = false;
        trails.Add(trail);
    }

    // LateUpdate runs after the Animator has posed the bones, so we can add to that pose.
    void LateUpdate()
    {
        string state = driver.Current;
        bool attacking = state == "Punch" || state == "Heavy" || state == "Ult";
        foreach (var trail in trails) trail.emitting = attacking;

        // Attacks snap into their pose; everything else eases in
        float speed = attacking ? 22f : 10f;
        current = Pose.Lerp(current, PoseFor(state), 1f - Mathf.Exp(-speed * Time.deltaTime));

        float swagger = 0f;
        if (state == "Walk" || state == "WalkBack")
            swagger = Mathf.Sin(Time.time * swaggerPerSecond * Mathf.PI * 2f) * swaggerDegrees;

        float twist = (current.twist + swagger) * strength;
        Quaternion halfTorso =
            Quaternion.AngleAxis(current.lean * strength * 0.5f, transform.right) *
            Quaternion.AngleAxis(twist * 0.5f, transform.up) *
            Quaternion.AngleAxis(current.tilt * strength * 0.5f, transform.forward);

        spine?.Apply(halfTorso);
        chest?.Apply(halfTorso);
        // The head turns back against the twist so the eyes stay on the opponent
        head?.Apply(Quaternion.AngleAxis(-twist * 0.8f, transform.up) *
                    Quaternion.AngleAxis(-current.chin * strength, transform.right));
    }
}
