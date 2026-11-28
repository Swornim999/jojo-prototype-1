using System;
using System.Collections;
using UnityEngine;

// A fighter is always in exactly ONE of these states.
public enum FighterState { Idle, Walk, Air, Attack, Block, HitStun, Dead, Stunned }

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
    public float jumpHeight = 1.2f;    // how high the body rises, in units (the fighter is 2 tall)
    public float gravityScale = 2.2f;  // heavier than real gravity, so the jump feels quick and weighty

    [Header("Attacks")]
    public GameObject hitbox;          // the child object that can hurt the opponent
    public AttackStats light = new AttackStats { damage = 5 };
    public AttackStats heavy = new AttackStats
    {
        damage = 15, knockback = 12f, startup = 0.30f, active = 0.15f, recovery = 0.50f
    };
    public AttackStats ult = new AttackStats
    {
        damage = 50, knockback = 18f, startup = 0.45f, active = 0.20f, recovery = 0.80f
    };

    [Header("Defence")]
    [Range(0f, 1f)] public float blockDamageMultiplier = 0.2f; // blocked hits only do 20% damage
    public float hitStunTime = 0.35f;                          // how long a real hit stuns you
    public float stunTime = 1.8f;          // while your Stand is out, a heavy blow leaves you dazed this long
    public float stunProtection = 2f;      // after recovering, you cannot be dazed again for this long

    [Header("Feel")]
    public float bufferWindow = 0.12f; // an attack pressed this long before you can act still counts
    public float hitStopTime = 0.06f;  // the tiny freeze when a hit lands (0 = off)

    [Header("Heavy attack: a punch combo that ends in a heavy blow")]
    public int lightsForHeavy = 3;     // normal attacks needed to unlock one heavy attack
    public float heavyComboTime = 3f;  // how long the whole combo lasts
    public int comboJabs = 7;          // quick punches before the heavy blow
    public float comboInterval = 0.3f; // time between those punches
    public int comboJabDamage = 1;     // the heavy blow does the rest of the heavy damage

    // The finishing blow does whatever the quick punches have not
    public int FinisherDamage => Mathf.Max(1, heavy.damage - comboJabs * comboJabDamage);

    // How many of the needed normal attacks have been used so far
    public int HeavyCharge { get; private set; }
    public bool HeavyReady => HeavyCharge >= lightsForHeavy;

    [Header("Ultimate: a punch barrage")]
    public int lightsForUlt = 5;           // normal attacks needed to unlock it ...
    public int heaviesForUlt = 3;          // ... together with this many heavy combos
    public float ultDuration = 7f;         // seconds of punching
    public float ultPunchInterval = 0.14f; // time between punches that land
    public int ultDamagePerPunch = 1;      // about 50 punches in total
    public float ultReach = 1.7f;          // how close the target must be for punches to land
    public float ultRushSpeed = 12f;       // how fast the attacker closes in

    public bool IsUlting { get; private set; }    // performing the barrage (cannot be interrupted)
    public bool IsPummeled { get; private set; }  // caught in the other fighter's barrage
    public int UltLights { get; private set; }  // progress toward the ultimate
    public int UltHeavies { get; private set; }
    public bool UltReady => !IsUlting && UltLights >= lightsForUlt && UltHeavies >= heaviesForUlt;

    [Header("Facing")]
    public Transform opponent;         // who to turn toward (drag the other fighter here)

    public FighterState State { get; private set; } = FighterState.Idle;

    // Which attack is playing right now (the animation script reads this)
    public AttackKind CurrentAttack { get; private set; } = AttackKind.None;

    // Goes up on every unblocked hit (the animation script uses it to restart the flinch)
    public int HitCount { get; private set; }

    // The time (Time.time) when the daze wears off
    public float StunEndsAt { get; private set; } = -999f;
    public bool IsStunned => State != FighterState.Dead && Time.time < StunEndsAt;

    // Other scripts (like MatchManager) can listen for this.
    public event Action<Fighter> Defeated;

    Rigidbody rb;
    Health health;
    FighterInput input;
    Hitbox hitboxScript;
    StandSummon stand;
    bool grounded;
    Coroutine attackRoutine;
    Coroutine stunRoutine;
    Fighter pummelVictim;   // who our barrage is holding
    float rushVelocity;     // sideways speed while closing in for the barrage

    // The input buffer remembers ONE attack press for a short time.
    AttackKind buffered = AttackKind.None;
    float bufferedTime;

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
        stand = GetComponent<StandSummon>(); // optional
        if (input == null) Debug.LogError(name + " needs an input component (KeyboardInput or DummyAIInput).");

        // Do not tip over, and stay on the fight line (no sliding in or out of the screen)
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate; // draw smooth movement between physics steps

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
        if (IsPummeled) return; // held in place until the barrage ends

        // Recovered from the daze
        if (State == FighterState.Stunned && !IsStunned) State = FighterState.Idle;

        // A short invisible line downward. If it hits something, we are standing on the ground.
        // 1.1 = capsule half-height (1) plus a little extra.
        // Triggers (hitboxes) are ignored: they are not floors.
        // The speed check stops the first frames of a jump from still counting as standing.
        grounded = Velocity.y <= 0.1f && Physics.Raycast(transform.position, Vector3.down, 1.1f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        input.Poll();
        // While dazed you can do nothing, and button presses are not saved for later
        if (State == FighterState.Stunned) return;
        FaceOpponent();

        if (input.StandPressed && stand != null) stand.TryToggle(State);

        // Remember attack presses, even while we are busy. This is the input buffer.
        if (input.AttackPressed) Buffer(AttackKind.Light);
        if (input.HeavyPressed) Buffer(AttackKind.Heavy);
        if (input.UltPressed) Buffer(AttackKind.Ult);

        // While attacking or stunned we cannot choose a new action.
        if (State == FighterState.Attack || State == FighterState.HitStun) return;
        if (IsStunned) return;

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

                // A heavy attack or an ultimate that has not been earned yet is ignored
                if (TryUseAttack(kind))
                {
                    AttackStats stats = light;
                    if (kind == AttackKind.Heavy) stats = heavy;
                    if (kind == AttackKind.Ult) stats = ult;
                    CurrentAttack = kind;
                    IEnumerator routine = Attack(stats);
                    if (kind == AttackKind.Heavy) routine = HeavyCombo(stats);
                    if (kind == AttackKind.Ult) routine = Barrage(stats);
                    attackRoutine = StartCoroutine(routine);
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
            float upward = JumpSpeedFor(jumpHeight, -Physics.gravity.y * gravityScale);
            Velocity = new Vector3(Velocity.x, upward, 0f); // keep sideways speed, set upward speed
            State = FighterState.Air;
        }
    }

    // FixedUpdate runs on a fixed physics timer, so movement feels the same on every computer.
    void FixedUpdate()
    {
        // Unity already applies normal gravity; this adds the extra part
        rb.AddForce(Physics.gravity * (gravityScale - 1f), ForceMode.Acceleration);

        switch (State)
        {
            case FighterState.Idle:
            case FighterState.Walk:
            case FighterState.Air:
                Velocity = new Vector3(input.Move * moveSpeed, Velocity.y, 0f);
                break;

            case FighterState.Block:
            case FighterState.Attack:
                // planted on the spot, except while rushing in for the barrage
                Velocity = new Vector3(rushVelocity, Velocity.y, 0f);
                break;

            case FighterState.HitStun:
            case FighterState.Stunned:
            case FighterState.Dead:
                // Let the knockback slide slow down to a stop
                float slowed = Mathf.MoveTowards(Velocity.x, 0f, 25f * Time.fixedDeltaTime);
                Velocity = new Vector3(slowed, Velocity.y, 0f);
                break;
        }
    }

    // The take-off speed that peaks at exactly this height (from v squared = 2 x g x h)
    public static float JumpSpeedFor(float height, float gravity) => Mathf.Sqrt(2f * gravity * height);

    // Normal attacks charge the heavy attack, and a heavy attack spends that charge.
    // Both kinds charge the ultimate, and the ultimate spends it all.
    // Returns false if this attack is not allowed yet.
    public bool TryUseAttack(AttackKind kind)
    {
        if (kind == AttackKind.Heavy)
        {
            if (!HeavyReady) return false;
            HeavyCharge = 0;
            UltHeavies = Mathf.Min(UltHeavies + 1, heaviesForUlt);
        }
        else if (kind == AttackKind.Light)
        {
            HeavyCharge = Mathf.Min(HeavyCharge + 1, lightsForHeavy);
            UltLights = Mathf.Min(UltLights + 1, lightsForUlt);
        }
        else if (kind == AttackKind.Ult)
        {
            if (!UltReady) return false;
            UltLights = 0;
            UltHeavies = 0;
        }
        return true;
    }

    // A new daze may only start once the last one is over and its protection has passed
    public static bool CanStartStun(float now, float lastStunEnd, float protection) =>
        now >= lastStunEnd + protection;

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
        Quaternion facing = Quaternion.Euler(0f, dx > 0f ? 0f : 180f, 0f);
        // Write only on a real turn: writing the transform every frame would undo the interpolation
        if (Quaternion.Angle(transform.rotation, facing) > 1f) transform.rotation = facing;
    }

    // An attack has three parts: start-up, active, recovery. Fighting games are built on this idea.
    IEnumerator Attack(AttackStats stats)
    {
        State = FighterState.Attack;

        // Give the hitbox this attack's damage and knockback before it switches on
        LoadHitbox(stats.damage, stats.knockback, false, true);

        // A Stand fights faster than its user, so every part of the attack is shorter while it is out
        float pace = stand != null ? stand.AttackTimeScale : 1f;

        yield return new WaitForSeconds(stats.startup * pace);

        if (hitbox != null) hitbox.SetActive(true);   // the attack can hurt now
        yield return new WaitForSeconds(stats.active * pace);

        if (hitbox != null) hitbox.SetActive(false);  // the attack can no longer hurt
        yield return new WaitForSeconds(stats.recovery * pace);

        State = FighterState.Idle;
        attackRoutine = null;
    }

    void LoadHitbox(int damage, float knockback, bool heavyBlow, bool freeze)
    {
        if (hitboxScript == null) return;
        hitboxScript.damage = damage;
        hitboxScript.knockback = knockback;
        hitboxScript.heavyBlow = heavyBlow;
        hitboxScript.freeze = freeze;
    }

    // The heavy attack: a string of quick punches, then one heavy blow (the only one that can stun).
    // Each moment is measured from the start, so the combo always lasts exactly heavyComboTime.
    IEnumerator HeavyCombo(AttackStats stats)
    {
        State = FighterState.Attack;
        float start = Time.time;

        for (int i = 0; i < comboJabs; i++)
        {
            float punchAt = start + stats.startup + i * comboInterval;
            yield return new WaitUntil(() => Time.time >= punchAt);
            LoadHitbox(comboJabDamage, 0f, false, false); // no push: the target stays in reach
            if (hitbox != null) hitbox.SetActive(true);
            yield return new WaitUntil(() => Time.time >= punchAt + 0.08f);
            if (hitbox != null) hitbox.SetActive(false);
        }

        // a short wind-up, then the heavy blow
        float blowAt = start + stats.startup + comboJabs * comboInterval + 0.1f;
        yield return new WaitUntil(() => Time.time >= blowAt);
        LoadHitbox(FinisherDamage, stats.knockback, true, true);
        if (hitbox != null) hitbox.SetActive(true);
        yield return new WaitUntil(() => Time.time >= blowAt + stats.active);
        if (hitbox != null) hitbox.SetActive(false);

        yield return new WaitUntil(() => Time.time >= start + heavyComboTime);
        State = FighterState.Idle;
        attackRoutine = null;
    }

    // The ultimate: close in, then punch for the whole duration. A target caught by it stays
    // on its feet until the barrage ends, even after its health is gone.
    IEnumerator Barrage(AttackStats stats)
    {
        State = FighterState.Attack;
        IsUlting = true;
        Fighter target = opponent != null ? opponent.GetComponent<Fighter>() : null;

        yield return new WaitForSeconds(stats.startup);

        float end = Time.time + ultDuration;
        float nextPunch = Time.time;
        while (Time.time < end)
        {
            float dx = target != null ? target.transform.position.x - transform.position.x : 0f;
            bool inReach = target != null && Mathf.Abs(dx) <= ultReach;
            rushVelocity = target != null && !inReach ? Mathf.Sign(dx) * ultRushSpeed : 0f;

            if (inReach && Time.time >= nextPunch)
            {
                if (pummelVictim == null && target.State != FighterState.Dead)
                {
                    pummelVictim = target;
                    target.BeginPummel();
                }
                if (pummelVictim != null) pummelVictim.TakeBarrageHit(ultDamagePerPunch);
                nextPunch = Time.time + ultPunchInterval;
            }
            yield return null;
        }

        rushVelocity = 0f;
        ReleaseVictim(); // now a knocked-out target falls

        yield return new WaitForSeconds(stats.recovery);
        IsUlting = false;
        State = FighterState.Idle;
        attackRoutine = null;
    }

    void ReleaseVictim()
    {
        if (pummelVictim != null) pummelVictim.EndPummel();
        pummelVictim = null;
    }

    // Stops whatever attack is running
    void CancelAttack()
    {
        if (attackRoutine != null) { StopCoroutine(attackRoutine); attackRoutine = null; }
        if (hitbox != null) hitbox.SetActive(false);
        IsUlting = false;
        rushVelocity = 0f;
        ReleaseVictim();
    }

    // Caught by a barrage: drop everything and take it
    public void BeginPummel()
    {
        if (State == FighterState.Dead) return;
        CancelAttack();
        if (stunRoutine != null) { StopCoroutine(stunRoutine); stunRoutine = null; }
        if (IsStunned) StunEndsAt = Time.time;
        buffered = AttackKind.None;
        IsPummeled = true;
        State = FighterState.HitStun;
        Velocity = new Vector3(0f, Velocity.y, 0f);
    }

    // One punch of the barrage. No knockback or hit stop, and no knockout yet.
    public void TakeBarrageHit(int damage)
    {
        if (!IsPummeled) return;
        health.TakeDamage(damage);
        HitCount++; // restarts the flinch animation
    }

    public void EndPummel()
    {
        if (!IsPummeled) return;
        IsPummeled = false;
        if (health.IsDead) Die();
        else State = FighterState.Idle;
    }

    void Die()
    {
        State = FighterState.Dead;
        Debug.Log(name + " was defeated");
        Defeated?.Invoke(this);
    }

    // Called by the opponent's Hitbox when an attack lands on us.
    public void TakeHit(int damage, Vector3 attackerPosition, float knockback,
                        bool heavyBlow = false, bool freeze = true)
    {
        // Nothing else lands during a barrage, and a barrage cannot be interrupted
        if (State == FighterState.Dead || IsPummeled || IsUlting) return;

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
        CancelAttack();
        buffered = AttackKind.None; // a press from before the hit should not fire afterwards

        health.TakeDamage(damage);
        HitCount++;

        // Only a heavy blow dazes, and only while your Stand is fighting. Later hits do not make it longer.
        if (heavyBlow && stand != null && stand.IsOut && CanStartStun(Time.time, StunEndsAt, stunProtection))
            StunEndsAt = Time.time + stunTime;

        // Brief freeze so the hit feels heavy
        if (freeze && hitStopTime > 0f) StartCoroutine(HitStop());

        if (health.IsDead)
        {
            Die();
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
        // After the flinch: stay dazed if the stun is still running
        if (State == FighterState.HitStun) State = IsStunned ? FighterState.Stunned : FighterState.Idle;
        stunRoutine = null;
    }
}
