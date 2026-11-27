using UnityEngine;

// A very simple test opponent: walk toward the target, then punch every so often.
// This is only a placeholder so you can test blocking and hit reactions.
// Later it will be replaced by the real finite state machine and behaviour tree.
public class DummyAIInput : FighterInput
{
    public Transform target;            // who to fight (drag the Player here)
    public float attackRange = 1.8f;    // how close before it punches
    public float attackCooldown = 1.5f; // seconds between punches

    float nextAttackTime;               // the earliest time it may punch again

    public override void Poll()
    {
        // Start every frame with "no buttons pressed"
        Move = 0f;
        JumpPressed = false;
        AttackPressed = false;
        BlockHeld = false;

        if (target == null) return;

        // Distance along the fight line (the X axis)
        float dx = target.position.x - transform.position.x;

        if (Mathf.Abs(dx) > attackRange)
        {
            Move = Mathf.Sign(dx); // too far: walk toward the target
        }
        else if (Time.time >= nextAttackTime)
        {
            AttackPressed = true;                          // close enough: punch
            nextAttackTime = Time.time + attackCooldown;   // and wait before the next one
        }
    }
}
