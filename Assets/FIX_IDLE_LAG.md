# Jojolion — Fix Idle Slanted Pose & Lag

Two specific issues reported: (1) Idle pose slanted backward, (2) Game feels laggy. Follow these fixes in order.

## Fix 1: Idle Pose Slanted Back — Root Cause & Fix

**Why this happens:** The Mixamo Idle clip often has a slight root motion offset (the character's center of mass moves backward slightly during the "idle breathing" loop). When Apply Root Motion is ON, this pushes the fighter backward every loop. When Loop Pose is not set, the loop boundary creates a visible pose snap.

**The rule:** Apply Root Motion must be OFF (your code moves the fighter via Rigidbody). BUT the clip itself must be authored as In Place (zero root X/Z offset).

### Step-by-Step Fix

**A. Select the Idle FBX in Project window**
- Check the Rig section: **Rig → Animation Type = Humanoid** (already done?)
- Check the Animation section: **Loop Time = ON**, **Loop Pose = ON**

**B. If Loop Pose = ON still slanted:**
1. Select the Idle animation clip (not the FBX, the actual clip asset, e.g., `X Bot@Fighting Idle`)
2. In the Inspector, find **Loop Time** and check it (must be ON)
3. Find **Loop Pose** and check it ON
4. If the pose is still slanted at the loop boundary:
   - Select the clip → **Animation** tab → **Loop Pose** section → click **Set** to bake the current pose as the loop rest pose
   - Or: use Blender to import the FBX, delete the root bone location keyframes on the X/Z axes, export, re-import

**C. Verify Apply Root Motion is OFF**
1. Select the GameObject with the Animator component in the scene
2. In the Animator component: **Apply Root Motion = OFF** (uncheck)
3. ALSO check the FBX import settings: **Rig → Apply Root Motion = OFF** — this is the import-level setting that overrides the component setting

**D. If using AnimationData globalSpeed:**
- If Jotaro's idle speed is set to something other than 1.0, the clip plays faster/slower, which can make the slant more apparent at certain speeds.
- Set `globalSpeed = 1.0` on all AnimationData assets for Idle, Walk, Block at minimum.

**E. The "Bake Into Pose" trick (last resort):**
1. Select the Idle clip in Project window
2. In Inspector: uncheck **Loop Time** temporarily
3. This lets you see the raw pose — if the character is leaning back, you need to fix the clip
4. Re-check Loop Time, set Loop Pose ON

## Fix 2: Game Lag / Frame Rate Drop

**Why this happens:** Several potential causes specific to the animation setup.

### A. Animator Update Mode — Most Likely
**The problem:** The Animator might be set to `Animate Physics` or have a high `Update` frequency causing unnecessary calculations.

**The fix:**
1. Select the Animator component on any character
2. Find **Update** dropdown — should be **Normal** (default)
3. Find **Execution Order** — ensure nothing unusual
4. If you have many characters with Animators, consider grouping them

**B. Overdraw / Extra Animatronics**
**The problem:** If every character has a separate Animator controller with 33+ states, and they're all active simultaneously, Unity has to evaluate all state transitions every frame.

**The fix:**
- The FighterAnimator I wrote uses `CrossFadeInFixedTime` with no transitions — this is efficient.
- Ensure you're NOT using an Animator Controller with actual Transitions and Parameters — your controller has NONE, which is good.
- If you have 5 characters each with an Animator, that's 5 Animators active. This is fine for 26-week student project scope.

**C. AnimationData.globalSpeed causing FixedUpdate desync**
**The problem:** If `globalSpeed` is set to something like 1.2 on the FighterAnimator, `animator.speed` affects the time scaling. Combined with `Time.timeScale` in code (which is 1.0 normally), this can cause the animation system to advance at different rates than physics.

**The fix:**
- Set `AnimationData.globalSpeed = 1.0` on ALL 5 AnimationData assets.
- Only adjust speed for specific characters if a clip is too short/long for the target timing.
- Do NOT leave globalSpeed at 1.2 or 0.9x permanently — use it only temporarily while adjusting clip lengths, then set to 1.0 and trim the clip in the Animation tab if needed.

**D. `LateUpdate` calling `CrossFadeInFixedTime` every frame**
**The problem:** The FighterAnimator `LateUpdate` checks `if (fighter.State == lastState && fighter.CurrentAttack == lastAttack) return;` — so it should skip if state hasn't changed. BUT if there's a bug where state changes every frame unnecessarily, it could cause lag.

**The fix:**
- Open `FighterAnimator.cs` — verify the `LateUpdate` logic:
  ```csharp
  if (fighter.State == lastState && fighter.CurrentAttack == lastAttack) return;
  lastState = fighter.State;
  lastAttack = fighter.CurrentAttack;
  ```
- This should prevent unnecessary CrossFade calls. If lag persists, add Debug.Log inside the if block to see how often it actually fires.

**E. Canvas / UI Overhead**
**The problem:** If you have a Canvas with lots of UI elements, or `Screen Space - Overhead` mode, this can cause lag unrelated to animations.

**The fix:**
- Test with the Game UI disabled (turn off the MatchManager or Canvas GameObject).
- If lag disappears, the issue is UI, not animation.

## Fix 3: Verify the Full Pipeline

**If Fixes 1-2 don't work, verify these fundamentals:**

### 1. Does the Animator have a Controller?
- Select your character → Animator component → Controller field
- Should be `Assets/Animations/AnimatorController.controller`
- If missing: drag the .controller file from Project window onto the slot

### 2. Are the Core 9 States in the Animator?
- Open the Animator Controller (double-click in Project window)
- Look at the State Machine — you should see: Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death
- If any are missing: the .controller file failed to import. Select it → click **Reimport**

### 3. Is the FighterAnimator Component Set Up?
- Each character needs `FighterAnimator` component
- `Fighter` slot: drag the Fighter script instance from the same GameObject
- `Animation Data`: leave as `None` for now (we're testing state names only)
- `blendTime`: 0.1f (default, fine)

### 4. Does Pressing Attack Buttons Actually Play Something?
- Enter Play Mode
- Press **Left Click** → should CrossFade to "Punch" state
- Press **C** → should CrossFade to "Heavy" state
- Press **F** → should CrossFade to "Ult" state
- Press **R** → should CrossFade to "Block" state (loops)
- Press **Space** → should CrossFade to "Jump" state
- Press **A/D** → should CrossFade to "Walk" state

**If NO animations play at all:**
- The Animator might be in "None" controller mode
- Check the Console for errors (MissingReferenceException, etc.)
- Make sure the `Fighter` reference is assigned in FighterAnimator

**If animations play but are laggy/slanted:**
- Apply Fix 1 (Loop Pose + Apply Root Motion OFF)
- Apply Fix 2B (set globalSpeed = 1.0 on all AnimationData)
- Test again

## Quick Test Checklist

□ Idle FBX has Loop Time ON + Loop Pose ON  
□ Animator component has Apply Root Motion OFF  
□ FBX import has Apply Root Motion OFF  
□ All AnimationData.globalSpeed = 1.0  
□ FighterAnimator Fighter slot assigned  
□ No Debug.Log errors in Console  
□ Left Click → Punch animation plays  
□ C → Heavy animation plays  
□ F → Ult animation plays  
□ R → Block loops  
□ Space → Jump plays  
□ A/D → Walk loops

If all ✅, you have a functioning core combat system. The slanted idle and lag should resolve with the Loop Pose + Root Motion fixes.

Still stuck? Reply with:
- Which ✅ boxes you can check
- Any error messages from Console
- Whether pressing buttons produces ANY animation or nothing at all