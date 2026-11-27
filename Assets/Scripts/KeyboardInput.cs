using UnityEngine;
using UnityEngine.InputSystem; // Unity's Input System package (reads the keyboard)

// Human control: A/D = move, Space = jump, J = punch, K = block.
public class KeyboardInput : FighterInput
{
    public override void Poll()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return; // no keyboard connected, do nothing

        // "isPressed" is true every frame the key is held down
        Move = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);

        // "wasPressedThisFrame" is true only on the single frame the key goes down
        JumpPressed = kb.spaceKey.wasPressedThisFrame;
        AttackPressed = kb.jKey.wasPressedThisFrame;

        BlockHeld = kb.kKey.isPressed;
    }
}
