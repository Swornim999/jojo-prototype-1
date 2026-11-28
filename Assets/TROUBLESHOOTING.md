# Jojolion — Animation System Troubleshooting

If "nothing is working in the game," follow these steps to identify and fix the issue.

## 1. Do You Have Compiler Errors in Console?
**Check:** Open Unity → look at the Console tab for any red error messages.

**If YES —** Fix the specific error first. Common issues:
- Missing `using UnityEngine;` — all your scripts should have this
- `AnimationData` not found — make sure `AnimationData.cs` is in `Assets/Scripts/`
- `AnimatorController` GUID mismatch — see step 2

**If NO errors —** continue to step 2.

## 2. Are Animator States Missing or Not Playing?
**Check:** Select your character in the scene. Look at the Animator component.

**What should appear:**
- An Animator Controller assigned (should be `Assets/Animations/AnimatorController.controller`)
- States: Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death (9 core states)
- Plus any extra states you've added (StandProj, StandRush, etc.)

**If states are missing:**
- The AnimatorController might not have imported correctly
- Make sure `Assets/Animations/AnimatorController.controller` exists and is valid
- Try re-importing: select the .controller file → click "Reimport" in the Inspector

**If states exist but don't play:**
- The FighterAnimator component must be on the same GameObject (or a child)
- The `Fighter` slot must be filled (drag your Fighter script instance here)
- The `AnimationData` slot should have an AnimationData asset assigned — OR leave blank to use state names

## 3. Is the FighterAnimator Not Crossing Fading?
**Check:** In Play Mode, press attack buttons. Are any animations playing?

**The FighterAnimator logic:**
- If `AnimationData` asset is assigned in Inspector → uses that character's specific clips
- If `AnimationData` is **blank** → falls back to using state names only (ClipFor method returns the state name string, and CrossFade plays that named state)

**TRY THIS:** Select your character → FighterAnimator component → find `Animation Data` field → **leave blank (None)**. Now try playing the game. If animations play using just the state names, the issue was with the AnimationData clip assignments.

## 4. Are Hitboxes Not Working?
**Check:** When you attack, does the hitbox cube activate?

**Important:** The hitbox is timed **in code**, NOT by animation events.
- `Fighter.cs` Attack coroutine activates `hitbox.SetActive(true)` at startup frame
- `Hitbox.cs` `OnTriggerEnter` detects collisions when the hitbox is active
- **Do not** add Animation Events to attack clips for hitbox control

**If hitboxes aren't working:**
- Make sure each character has a `Hitbox` GameObject child (a cube in front)
- The `Hitbox` component's `hitbox` field in `Fighter` must be assigned (drag the cube)
- Check that `Fighter.attackRoutine` is starting (look at Console for Debug.Log messages)

## 5. Are Stand Moves Not Working?
**Check:** StandProj/StandRush animations not playing.

**Mixamo has NO Stand animations.** The cheat method:
- Character plays the Stand animation clip (Proj/Rush/Dash/Stun)
- Particle effects + sound sell the Stand's presence
- Stand is NOT a separate 3D model (unless you want to add one)

**If Stand animations don't play:**
- Make sure the Stand clip is assigned in the AnimationData asset
- Or leave AnimationData blank and the FighterAnimator will play the state by name if it exists in the Animator

## 6. How to Properly Set Up the Full System

If steps 1-4 work but you want the full system:

**Step A — Create AnimationData assets:**
1. In Project window: `Assets > Create > Jojolion > Animation Data`
2. Do this 5 times (or use the menu for Jotaro, Kakyoin, etc.)
3. Select each AnimationData asset
4. Drag your imported Mixamo clips into the matching fields:
   - Core: Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death
   - Stand: StandProj, StandRush, StandDash, StandStun
   - Others as desired

**Step B — Assign OverrideControllers:**
1. Select each character model in the scene
2. Find `FighterAnimator` component
3. Drag the appropriate OverrideController into `Animation Data`:
   - Jotaro → JotaroOverrideController
   - Kakyoin → KakyoinOverrideController
   - Polnareff → PolnareffOverrideController
   - Hol Horse → HolHorseOverrideController
   - DIO → DIOOverrideController

**Step C — Verify the Animator has all states:**
1. Select the Animator component
2. Make sure the Controller is `Assets/Animations/AnimatorController.controller`
3. Open the Controller controller → look at the State Machine
4. You should see all states listed (idle through matchbad)
5. If any are missing, the .controller file may have failed to import

**Step D — Test:**
1. Enter Play Mode
2. Press A/D to move, Space to jump, Left Click to punch, C for heavy, F for ult, R to block
3. The FighterAnimator should CrossFade to the correct state by name

## Still Not Working?
Reply with:
- The exact error message from Unity Console
- What IS happening (or not happening) in-game
- Which of the above steps you've already tried

I'll help you fix the specific issue.