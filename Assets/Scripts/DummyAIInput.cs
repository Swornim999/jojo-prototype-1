using UnityEngine;

// A very simple test opponent: walk toward the target, then punch every so often.
// This is only a placeholder so you can test blocking and hit reactions.
// Later it will be replaced by the real finite state machine and behaviour tree.
public class DummyAIInput : FighterInput
{
    public Transform target;            // who to fight (drag the Player here)
    public float attackRange = 1.8f;    // how close before it punches
    public float attackCooldown = 1.5f; // seconds between punches

    public float standDelay = 3f;       // seconds into the fight before it calls its Stand (below 0 = never)

    float nextAttackTime;               // the earliest time it may punch again
    StandSummon stand;
    Fighter self;

    void Awake()
    {
        stand = GetComponent<StandSummon>();
        self = GetComponent<Fighter>();
    }

    public override void Poll()
    {
        // Start every frame with "no buttons pressed"
        Move = 0f;
        JumpPressed = false;
        AttackPressed = false;
        HeavyPressed = false;
        UltPressed = false;
        BlockHeld = false;
        // Keeps asking until the Stand is out (the request is ignored while it is attacking or stunned)
        StandPressed = stand != null && !stand.IsOut && standDelay >= 0f && Time.timeSinceLevelLoad >= standDelay;

        if (target == null) return;

        // Distance along the fight line (the X axis)
        float dx = target.position.x - transform.position.x;

        if (Mathf.Abs(dx) > attackRange)
        {
            Move = Mathf.Sign(dx); // too far: walk toward the target
        }
        else if (Time.time >= nextAttackTime)
        {
            // close enough: the ultimate when it is ready, then the heavy blow once earned, otherwise punch
            if (self != null && self.UltReady) UltPressed = true;
            else if (self != null && self.HeavyReady) HeavyPressed = true;
            else AttackPressed = true;
            // and wait before the next one (a shorter wait while its Stand is fighting)
            nextAttackTime = Time.time + attackCooldown * (stand != null ? stand.AttackTimeScale : 1f);
        }
    }
}
