using System;
using System.Collections;
using UnityEngine;

// A fighter is always in exactly ONE of these states.
public enum FighterState { Idle, Walk, Air, Attack, Block, HitStun, Dead }

// Which attack button was pressed (used by the input buffer).
public enum AttackKind { None, Light, Heavy, Ult }

// The numbers that describe ONE attack. A light attack and a heavy attack
// are just two different sets of these numbers (this is the first step toward data-driven moves).
[Serializable]
public class AttackStats
{
    public int damage = 10;
    public float knockback = 6f;
    public float startup = 0.10f;   // wind-up before the attack can hit (seconds)
    public float active = 0.15f;    // how long the attack can hit
    public float recovery = 0.25f;  // cool-down where you cannot act
}

// The fighter's body. It reads a FighterInput (human or AI), then moves, jumps,
// attacks, blocks and reacts to hits. Put this on the capsule.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Health))]
public class Fighter : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpSpeed = 8f;

    [Header("Attacks")]
    public GameObject hitbox;          // the child object that can hurt the opponent
    public AttackStats light = new AttackStats();
    public AttackStats heavy = new AttackStats
    {
        damage = 25, knockback = 12f, startup = 0.30f, active = 0.15f, recovery = 0.50f
    };
    public AttackStats ult = new AttackStats
    {
        damage = 50, knockback = 18f, startup = 0.45f, active = 0.20f, recovery = 0.80f
    };

    [Header("Defence")]
    [Range(0f, 1f)] public float blockDamageMultiplier = 0.2f; // blocked hits only do 20% damage
    public float hitStunTime = 0.35f;                          // how long a real hit stuns you

    [Header("Feel")]
    public float bufferWindow = 0.12f; // an attack pressed this long before you can act still counts
    public float hitStopTime = 0.06f;  // the tiny freeze when a hit lands (0 = off)
    public float ultCooldown = 8f;     // seconds before the ult can be used again (placeholder until the Stand meter)

    [Header("Facing")]
    public Transform opponent;         // who to turn toward (drag the other fighter here)

    public FighterState State { get; private set; } = FighterState.Idle;

    // Which attack is playing right now (the animation script reads this)
    public AttackKind CurrentAttack { get; private set; } = AttackKind.None;

    // Other scripts (like MatchManager) can listen for this.
    public event Action<Fighter> Defeated;

    Rigidbody rb;
    Health health;
    FighterInput input;
    Hitbox hitboxScript;
    bool grounded;
    Coroutine attackRoutine;
    Coroutine stunRoutine;

    // The input buffer remembers ONE attack press for a short time.
    AttackKind buffered = AttackKind.None;
    float bufferedTime;
    float nextUltTime;                 // the earliest time the ult can be used again

    // Unity 6 renamed rb.velocity to rb.linearVelocity.
    // This small helper works in both so you do not need to care which version you have.
    Vector3 Velocity
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }

    void Awake()
    {
        Time.timeScale = 1f; // safety: a scene reload during a hit stop must not leave the game frozen

        rb = GetComponent<Rigidbody>();
        health = GetComponent<Health>();
        input = GetComponent<FighterInput>();
        if (input == null) Debug.LogError(name + " needs an input component (KeyboardInput or DummyAIInput).");

        // Do not tip over, and stay on the fight line (no sliding in or out of the screen)
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

        if (hitbox != null)
        {
            hitboxScript = hitbox.GetComponent<Hitbox>(); // so each attack can set its own damage
            hitbox.SetActive(false);                      // the punch starts switched off
        }
    }

    // Update runs every frame: read input and decide what state we are in.
    void Update()
    {
        if (State == FighterState.Dead || input == null) return;

        // A short invisible line downward. If it hits something, we are standing on the ground.
        // 1.1 = capsule half-height (1) plus a little extra.
        grounded = Physics.Raycast(transform.position, Vector3.down, 1.1f);

        input.Poll();
        FaceOpponent();

        // Remember attack presses, even while we are busy. This is the input buffer.
        if (input.AttackPressed) Buffer(AttackKind.Light);
        if (input.HeavyPressed) Buffer(AttackKind.Heavy);
        if (input.UltPressed) Buffer(AttackKind.Ult);

        // While attacking or stunned we cannot choose a new action.
        if (State == FighterState.Attack || State == FighterState.HitStun) return;

        // Free to act: is there a recent attack press waiting?
        if (buffered != AttackKind.None)
        {
            bool stillFresh = Time.time - bufferedTime <= bufferWindow;
            if (!stillFresh)
            {
                buffered = AttackKind.None;             // too old, forget it
            }
            else if (grounded)
            {
                AttackKind kind = buffered;
                buffered = AttackKind.None;             // used up

                // The ult can only be used when its cooldown is over; otherwise the press is ignored
                bool ultNotReady = kind == AttackKind.Ult && Time.time < nextUltTime;
                if (!ultNotReady)
                {
                    AttackStats stats = light;
                    if (kind == AttackKind.Heavy) stats = heavy;
                    if (kind == AttackKind.Ult)
                    {
                        stats = ult;
                        nextUltTime = Time.time + ultCooldown;
                    }
                    CurrentAttack = kind;
                    attackRoutine = StartCoroutine(Attack(stats));
                    return;
                }
            }
        }

        if (!grounded)
            State = FighterState.Air;
        else if (input.BlockHeld)
            State = FighterState.Block;
        else
            State = Mathf.Abs(input.Move) > 0.1f ? FighterState.Walk : FighterState.Idle;

        if (input.JumpPressed && grounded && State != FighterState.Block)
        {
            Velocity = new Vector3(Velocity.x, jumpSpeed, 0f); // keep sideways speed, set upward speed
            State = FighterState.Air;
        }
    }

    // FixedUpdate runs on a fixed physics timer, so movement feels the same on every computer.
    void FixedUpdate()
    {
        switch (State)
        {
            case FighterState.Idle:
            case FighterState.Walk:
            case FighterState.Air:
                Velocity = new Vector3(input.Move * moveSpeed, Velocity.y, 0f);
                break;

            case FighterState.Block:
            case FighterState.Attack:
                Velocity = new Vector3(0f, Velocity.y, 0f); // planted on the spot
                break;

            case FighterState.HitStun:
            case FighterState.Dead:
                // Let the knockback slide slow down to a stop
                float slowed = Mathf.MoveTowards(Velocity.x, 0f, 25f * Time.fixedDeltaTime);
                Velocity = new Vector3(slowed, Velocity.y, 0f);
                break;
        }
    }

    void Buffer(AttackKind kind)
    {
        buffered = kind;
        bufferedTime = Time.time;
    }

    // Turn to look at the opponent. Rotating the whole fighter also flips the hitbox to the right side.
    void FaceOpponent()
    {
        if (opponent == null) return;
        if (State == FighterState.Attack || State == FighterState.HitStun) return; // no flipping mid-attack

        float dx = opponent.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.05f) return; // standing exactly on top, keep facing
        transform.rotation = Quaternion.Euler(0f, dx > 0f ? 0f : 180f, 0f);
    }

    // An attack has three parts: start-up, active, recovery. Fighting games are built on this idea.
    IEnumerator Attack(AttackStats stats)
    {
        State = FighterState.Attack;

        // Give the hitbox this attack's damage and knockback before it switches on
        if (hitboxScript != null)
        {
            hitboxScript.damage = stats.damage;
            hitboxScript.knockback = stats.knockback;
        }

        yield return new WaitForSeconds(stats.startup);

        if (hitbox != null) hitbox.SetActive(true);   // the attack can hurt now
        yield return new WaitForSeconds(stats.active);

        if (hitbox != null) hitbox.SetActive(false);  // the attack can no longer hurt
        yield return new WaitForSeconds(stats.recovery);

        State = FighterState.Idle;
        attackRoutine = null;
    }

    // Called by the opponent's Hitbox when an attack lands on us.
    public void TakeHit(int damage, Vector3 attackerPosition, float knockback)
    {
        if (State == FighterState.Dead) return;

        // transform.right points the way we are facing. Is the attacker in front of us?
        Vector3 toAttacker = (attackerPosition - transform.position).normalized;
        bool attackerInFront = Vector3.Dot(transform.right, toAttacker) > 0f;

        float pushDirection = Mathf.Sign(transform.position.x - attackerPosition.x); // away from attacker

        // Blocking works only against attacks coming from the front
        if (State == FighterState.Block && attackerInFront)
        {
            int reduced = Mathf.Max(1, Mathf.RoundToInt(damage * blockDamageMultiplier));
            health.TakeDamage(reduced);
            Velocity = new Vector3(pushDirection * knockback * 0.4f, Velocity.y, 0f); // small push
            return;
        }

        // A real hit: cancel whatever we were doing
        if (attackRoutine != null) { StopCoroutine(attackRoutine); attackRoutine = null; }
        if (hitbox != null) hitbox.SetActive(false);
        buffered = AttackKind.None; // a press from before the hit should not fire afterwards

        health.TakeDamage(damage);

        // Brief freeze so the hit feels heavy
        if (hitStopTime > 0f) StartCoroutine(HitStop());

        if (health.IsDead)
        {
            State = FighterState.Dead;
            Debug.Log(name + " was defeated");
            Defeated?.Invoke(this);
            return;
        }

        Velocity = new Vector3(pushDirection * knockback, Velocity.y, 0f); // knockback
        if (stunRoutine != null) StopCoroutine(stunRoutine);
        stunRoutine = StartCoroutine(HitStun());
    }

    // Freezes the whole game for a split second. WaitForSecondsRealtime keeps counting while time is frozen.
    IEnumerator HitStop()
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(hitStopTime);
        Time.timeScale = 1f;
    }

    IEnumerator HitStun()
    {
        State = FighterState.HitStun;
        yield return new WaitForSeconds(hitStunTime);
        if (State == FighterState.HitStun) State = FighterState.Idle;
        stunRoutine = null;
    }
}
