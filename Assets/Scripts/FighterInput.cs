using UnityEngine;

// FighterInput is the "steering wheel" of a fighter.
// The Fighter never asks "which key was pressed?". It only reads these values.
// Anything can fill them in: the keyboard, a gamepad, or an AI brain.
// This is what lets us swap a human for an AI (and later add 2 players) with no changes to Fighter.
public abstract class FighterInput : MonoBehaviour
{
    public float Move;          // -1 = left, 0 = stand still, 1 = right
    public bool JumpPressed;    // true only on the frame the jump button went down
    public bool AttackPressed;  // true only on the frame the light attack button went down
    public bool HeavyPressed;   // true only on the frame the heavy attack button went down
    public bool UltPressed;     // true only on the frame the ultimate attack button went down
    public bool BlockHeld;      // true for as long as block is held
    public bool StandPressed;   // true only on the frame the Stand button went down

    // Fighter calls this once every frame. Child classes fill in the values above.
    public abstract void Poll();
}
