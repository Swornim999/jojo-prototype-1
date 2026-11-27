using System;
using System.Collections;
using UnityEngine;

// A fighter is always in exactly ONE of these states.
public enum FighterState { Idle, Walk, Air, Attack, Block, HitStun, Dead }

// The fighter's body. It reads a FighterInput (human or AI), then moves, jumps,
// punches, blocks and reacts to hits. Put this on the capsule.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Health))]
public class Fighter : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpSpeed = 8f;

    [Header("Attack (times in seconds)")]
    public GameObject hitbox;          // the child object that can hurt the opponent
    public float startup = 0.10f;      // wind-up before the punch can hit
    public float active = 0.15f;       // how long the punch can hit
    public float recovery = 0.25f;     // cool-down where you cannot act

    [Header("Defence")]
    [Range(0f, 1f)] public float blockDamageMultiplier = 0.2f; // blocked hits only do 20% damage
    public float hitStunTime = 0.35f;                          // how long a real hit stuns you

    [Header("Facing")]
    public Transform opponent;         // who to turn toward (drag the other fighter here)

    public FighterState State { get; private set; } = FighterState.Idle;

    // Other scripts (like a chapter manager later) can listen for this.
    public event Action<Fighter> Defeated;

    Rigidbody rb;
    Health health;
    FighterInput input;
    bool grounded;
    Coroutine attackRoutine;
    Coroutine stunRoutine;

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
        rb = GetComponent<Rigidbody>();
        health = GetComponent<Health>();
        input = GetComponent<FighterInput>();
        if (input == null) Debug.LogError(name + " needs an input component (KeyboardInput or DummyAIInput).");

        // Do not tip over, and stay on the fight line (no sliding in or out of the screen)
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

        if (hitbox != null) hitbox.SetActive(false); // the punch starts switched off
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

        // While punching or stunned we cannot choose a new action.
        if (State == FighterState.Attack || State == FighterState.HitStun) return;

        if (input.AttackPressed && grounded)
        {
            attackRoutine = StartCoroutine(Attack());
            return;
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

    // Turn to look at the opponent. Rotating the whole fighter also flips the hitbox to the right side.
    void FaceOpponent()
    {
        if (opponent == null) return;
        if (State == FighterState.Attack || State == FighterState.HitStun) return; // no flipping mid-punch

        float dx = opponent.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.05f) return; // standing exactly on top, keep facing
        transform.rotation = Quaternion.Euler(0f, dx > 0f ? 0f : 180f, 0f);
    }

    // A punch has three parts: start-up, active, recovery. Fighting games are built on this idea.
    IEnumerator Attack()
    {
        State = FighterState.Attack;
        yield return new WaitForSeconds(startup);

        if (hitbox != null) hitbox.SetActive(true);   // the punch can hurt now
        yield return new WaitForSeconds(active);

        if (hitbox != null) hitbox.SetActive(false);  // the punch can no longer hurt
        yield return new WaitForSeconds(recovery);

        State = FighterState.Idle;
        attackRoutine = null;
    }

    // Called by the opponent's Hitbox when a punch lands on us.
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

        health.TakeDamage(damage);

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

    IEnumerator HitStun()
    {
        State = FighterState.HitStun;
        yield return new WaitForSeconds(hitStunTime);
        if (State == FighterState.HitStun) State = FighterState.Idle;
        stunRoutine = null;
    }
}
