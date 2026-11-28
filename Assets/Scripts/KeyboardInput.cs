using UnityEngine;
using UnityEngine.InputSystem; // Unity's Input System package (reads keyboard and mouse)

// Human control: A/D = move, Space = jump, R = block,
// Left click = attack, C = heavy attack, X = ultimate attack, Q = call or dismiss the Stand.
public class KeyboardInput : FighterInput
{
    public override void Poll()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null)
        {
            // "isPressed" is true every frame the key is held down
            Move = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            BlockHeld = kb.rKey.isPressed;

            // "wasPressedThisFrame" is true only on the single frame the key goes down
            JumpPressed = kb.spaceKey.wasPressedThisFrame;
            HeavyPressed = kb.cKey.wasPressedThisFrame;
            UltPressed = kb.xKey.wasPressedThisFrame;
            StandPressed = kb.qKey.wasPressedThisFrame;
        }

        if (mouse != null)
        {
            AttackPressed = mouse.leftButton.wasPressedThisFrame;
        }
    }
}
